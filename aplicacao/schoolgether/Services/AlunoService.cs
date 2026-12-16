using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using schoolgether.Models;

namespace schoolgether.Services
{
    /// <summary>Entrega de um trabalho feito fora da app: texto e/ou ficheiro (foto, PDF…) para o professor ver.</summary>
    public class EntregaFora
    {
        public int TrabalhoId { get; set; }
        public string Texto { get; set; } = string.Empty;
        public string? Ficheiro { get; set; }
        public string? NomeFicheiro { get; set; }
        public DateTime Quando { get; set; }
    }

    /// <summary>Pergunta de um aluno a um professor, com a resposta quando existir.</summary>
    public class Duvida
    {
        public int Id { get; set; }
        public string Aluno { get; set; } = string.Empty;
        public string Disciplina { get; set; } = string.Empty;
        public int? TrabalhoId { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime Quando { get; set; }
        public string? Resposta { get; set; }
        public string? Professor { get; set; }
        public DateTime? RespondidaEm { get; set; }
        public bool RespostaVista { get; set; }
    }

    /// <summary>Dados do lado do aluno: notas juntas, entregas com anexo, rascunhos, objetivos, avisos lidos e dúvidas.
    /// A conta de demonstração usa as chaves antigas (o docente de demonstração vê esses dados);
    /// cada conta real (API) tem as suas próprias chaves, para não ver o trabalho do aluno de exemplo.</summary>
    public static class AlunoService
    {
        // ---------- conta ----------

        /// <summary>Conta de aluno real (API), diferente da conta de demonstração.</summary>
        public static bool ContaReal => SessionService.Current is { Role: "aluno" } c
            && !c.Email.Equals(AuthService.Aluno.Email, StringComparison.OrdinalIgnoreCase);

        /// <summary>Nome do aluno: o da conta com sessão iniciada, ou o aluno de demonstração (visto pelo docente).</summary>
        public static string Nome => ContaReal ? SessionService.Current!.Nome : AuthService.Aluno.Nome;

        /// <summary>Chave de armazenamento própria de cada conta real; a de demonstração fica igual.</summary>
        public static string Chave(string baseChave)
        {
            return ContaReal ? Regras.ChaveConta(baseChave, SessionService.Current!.Email) : baseChave;
        }

        private static T Ler<T>(string chave, T vazio)
        {
            try { return Cofre.Ler(chave) is { Length: > 0 } t ? JsonSerializer.Deserialize<T>(t) ?? vazio : vazio; }
            catch (JsonException) { return vazio; }
        }

        private static void Gravar<T>(string chave, T valor) => Cofre.Gravar(chave, JsonSerializer.Serialize(valor));

        // ---------- notas (uma só fonte para todas as páginas) ----------

        /// <summary>Todas as avaliações do aluno: notas da escola, trabalhos feitos na app e notas dadas pelo professor.</summary>
        public static List<Nota> Notas()
        {
            var lista = ContaReal ? new List<Nota>() : EscolaService.Notas.ToList();
            foreach (var s in TarefasService.Submissoes.Where(s => TarefasService.TemPerguntas(s.TrabalhoId)))
                if (EscolaService.Trabalhos.FirstOrDefault(t => t.Id == s.TrabalhoId) is { } t)
                    lista.Add(new Nota(t.Disciplina, $"Trabalho na app: {t.Titulo}", TarefasService.Nota(s), s.Enviado));
            foreach (var t in EscolaService.TrabalhosDoAluno.Where(t => !TarefasService.TemPerguntas(t.Id)))
                if (ProfessorService.NotaManual(t.Id, Nome) is { } n)
                    lista.Add(new Nota(t.Disciplina, $"Trabalho: {t.Titulo}", n, t.Entrega ?? DateTime.Today));
            return lista.OrderBy(n => n.Data).ToList();
        }

        public static double? Media() => EscolaService.Media(Notas().Select(n => n.Valor));

        // ---------- entregas fora da app ----------
        private const string EntregasKey = "entregas_fora";

        public static List<EntregaFora> Entregas => Ler(Chave(EntregasKey), new List<EntregaFora>());

        public static EntregaFora? EntregaDe(int trabalhoId) => Entregas.FirstOrDefault(e => e.TrabalhoId == trabalhoId);

        public static async Task EntregarAsync(int trabalhoId, string texto, FileResult? ficheiro)
        {
            var lista = Entregas;
            var anterior = lista.FirstOrDefault(e => e.TrabalhoId == trabalhoId);
            var entrega = new EntregaFora { TrabalhoId = trabalhoId, Texto = texto.Trim(), Quando = DateTime.Now, Ficheiro = anterior?.Ficheiro, NomeFicheiro = anterior?.NomeFicheiro };
            if (ficheiro is not null)
            {
                var pasta = Path.Combine(FileSystem.AppDataDirectory, "entregas");
                Directory.CreateDirectory(pasta);
                var destino = Path.Combine(pasta, $"{Chave("t")}_{trabalhoId}{Path.GetExtension(ficheiro.FileName)}");
                await using (var origem = await ficheiro.OpenReadAsync())
                await using (var saida = File.Create(destino))
                    await origem.CopyToAsync(saida);
                entrega.Ficheiro = destino;
                entrega.NomeFicheiro = ficheiro.FileName;
            }
            lista.RemoveAll(e => e.TrabalhoId == trabalhoId);
            lista.Add(entrega);
            Gravar(Chave(EntregasKey), lista);
            if (!EscolaService.Entregues.Contains(trabalhoId)) EscolaService.AlternarEntregue(trabalhoId);
        }

        public static void AnularEntrega(int trabalhoId)
        {
            var lista = Entregas;
            if (lista.FirstOrDefault(e => e.TrabalhoId == trabalhoId) is { Ficheiro: { } f } && File.Exists(f))
                File.Delete(f);
            lista.RemoveAll(e => e.TrabalhoId == trabalhoId);
            Gravar(Chave(EntregasKey), lista);
            if (EscolaService.Entregues.Contains(trabalhoId)) EscolaService.AlternarEntregue(trabalhoId);
        }

        // ---------- rascunhos dos trabalhos na app ----------
        private static string ChaveRascunho(int id) => Chave($"rascunho_{id}");

        public static int[]? Rascunho(int trabalhoId)
        {
            var r = Ler<int[]?>(ChaveRascunho(trabalhoId), null);
            return r is { Length: > 0 } && r.Any(x => x >= 0) ? r : null;
        }

        public static void GuardarRascunho(int trabalhoId, int[] respostas) => Gravar(ChaveRascunho(trabalhoId), respostas);

        public static void ApagarRascunho(int trabalhoId) => Preferences.Default.Remove(ChaveRascunho(trabalhoId));

        // ---------- objetivos pessoais ----------
        private const string ObjetivosKey = "objetivos_aluno";

        public static List<Objetivo> Objetivos =>
            Preferences.Default.ContainsKey(Chave(ObjetivosKey))
                ? Ler(Chave(ObjetivosKey), new List<Objetivo>())
                : (ContaReal ? new List<Objetivo>() : EscolaService.Objetivos.ToList());

        public static void GuardarObjetivos(List<Objetivo> lista) => Gravar(Chave(ObjetivosKey), lista);

        // ---------- avisos lidos ----------
        private const string AvisosVistosKey = "avisos_vistos_ate";

        public static DateTime AvisosVistosAte => new(Preferences.Default.Get(Chave(AvisosVistosKey), 0L));

        public static int AvisosNovos => EscolaService.AvisosDoAluno.Count(a => a.Quando > AvisosVistosAte);

        public static void MarcarAvisosVistos() => Preferences.Default.Set(Chave(AvisosVistosKey), DateTime.Now.Ticks);

        // ---------- dúvidas ao professor (partilhadas: o docente lê as mesmas) ----------
        private const string DuvidasKey = "duvidas";

        public static List<Duvida> TodasDuvidas => Ler(DuvidasKey, new List<Duvida>());

        public static List<Duvida> MinhasDuvidas => TodasDuvidas.Where(d => d.Aluno == Nome).OrderByDescending(d => d.Quando).ToList();

        public static int RespostasNovas => MinhasDuvidas.Count(d => d.Resposta is not null && !d.RespostaVista);

        public static void Perguntar(string disciplina, string texto, int? trabalhoId)
        {
            var lista = TodasDuvidas;
            lista.Add(new Duvida
            {
                Id = lista.Select(d => d.Id).DefaultIfEmpty(0).Max() + 1,
                Aluno = Nome, Disciplina = disciplina, TrabalhoId = trabalhoId, Texto = texto.Trim(), Quando = DateTime.Now
            });
            Gravar(DuvidasKey, lista);
        }

        public static void Responder(int id, string resposta, string professor)
        {
            var lista = TodasDuvidas;
            if (lista.FirstOrDefault(d => d.Id == id) is not { } d) return;
            d.Resposta = resposta.Trim();
            d.Professor = professor;
            d.RespondidaEm = DateTime.Now;
            d.RespostaVista = false;
            Gravar(DuvidasKey, lista);
        }

        public static void MarcarRespostasVistas()
        {
            var lista = TodasDuvidas;
            foreach (var d in lista.Where(d => d.Aluno == Nome && d.Resposta is not null)) d.RespostaVista = true;
            Gravar(DuvidasKey, lista);
        }

        // ---------- direito ao apagamento (RGPD) ----------

        /// <summary>Apaga deste dispositivo o trabalho do aluno com sessão iniciada: respostas, entregas (e ficheiros),
        /// rascunhos, objetivos, avisos lidos, as suas dúvidas e as mensagens.</summary>
        public static void ApagarDadosDaConta()
        {
            foreach (var e in Entregas.Where(e => e.Ficheiro is not null && File.Exists(e.Ficheiro)))
                File.Delete(e.Ficheiro!);
            foreach (var t in EscolaService.Trabalhos) Preferences.Default.Remove(ChaveRascunho(t.Id));
            foreach (var k in new[] { EntregasKey, ObjetivosKey, AvisosVistosKey, "submissoes", "trabalhos_entregues" })
                Preferences.Default.Remove(Chave(k));
            var nome = Nome;
            Gravar(DuvidasKey, TodasDuvidas.Where(d => d.Aluno != nome).ToList());
            ChatService.ApagarDoAluno();
        }

        /// <summary>Tudo o que a app guarda sobre o aluno com sessão iniciada, para exportar (portabilidade).</summary>
        public static object DadosDaConta() => new
        {
            Notas = Notas(),
            Entregues = EscolaService.Entregues,
            Respostas = TarefasService.Submissoes,
            EntregasForaDaApp = Entregas.Select(e => new { e.TrabalhoId, e.Texto, e.NomeFicheiro, e.Quando }),
            Objetivos,
            Duvidas = MinhasDuvidas.Select(d => new { d.Disciplina, d.TrabalhoId, d.Texto, d.Quando, d.Resposta, d.Professor, d.RespondidaEm })
        };

        /// <summary>Dúvidas das disciplinas que o docente ensina (as por responder primeiro).</summary>
        public static List<Duvida> DuvidasDoDocente()
        {
            var minhas = EscolaService.Turmas.SelectMany(t => t.Disciplinas).Where(d => d.Professor == EscolaService.NomeDocente).Select(d => d.Nome).ToHashSet();
            return TodasDuvidas.Where(d => minhas.Contains(d.Disciplina))
                .OrderBy(d => d.Resposta is not null).ThenByDescending(d => d.Quando).ToList();
        }
    }
}
