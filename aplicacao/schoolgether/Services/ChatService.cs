using System.Text.Json;

namespace schoolgether.Services
{
    /// <summary>Uma mensagem do chat.</summary>
    public class MensagemChat
    {
        public int Id { get; set; }
        public string Autor { get; set; } = string.Empty;
        public bool DoDocente { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime Quando { get; set; }
        /// <summary>Apagada pelo autor (ou pelo professor, no grupo): o texto é eliminado, fica só o aviso.</summary>
        public bool Apagada { get; set; }
    }

    /// <summary>Conversa guardada: as mensagens e até quando cada pessoa já leu.</summary>
    public class ConversaGuardada
    {
        public string Id { get; set; } = string.Empty;
        public List<MensagemChat> Mensagens { get; set; } = new();
        public Dictionary<string, DateTime> Vistos { get; set; } = new();
    }

    /// <summary>Conversa vista por quem tem a sessão iniciada.</summary>
    public record Conversa(string Id, bool Grupo, string Titulo, string Detalhe, MensagemChat? Ultima, int PorLer);

    /// <summary>
    /// Chat entre professores e alunos: conversas privadas (aluno ↔ professor) e o grupo da turma em cada disciplina.
    /// Não há conversas privadas entre alunos. Cada pessoa só abre as conversas em que participa.
    /// Na demonstração ficam neste dispositivo (cifradas); entre dispositivos precisam da API.
    /// </summary>
    public static class ChatService
    {
        private const string Chave = "chat_conversas";
        public const int MaximoCarateres = 1000;

        private static List<ConversaGuardada> Ler()
        {
            try { return Cofre.Ler(Chave) is { Length: > 0 } t ? JsonSerializer.Deserialize<List<ConversaGuardada>>(t) ?? new() : new(); }
            catch (JsonException) { return new(); }
        }

        private static void Gravar(List<ConversaGuardada> lista) => Cofre.Gravar(Chave, JsonSerializer.Serialize(lista));

        // ---------- quem sou ----------
        public static bool SouDocente => SessionService.Current?.Role == "docente";
        private static bool SouAluno => SessionService.Current?.Role == "aluno";
        private static string Eu => SouDocente ? EscolaService.NomeDocenteAtual : AlunoService.Nome;
        private static string Leitor => SouDocente ? "docente" : $"aluno:{AlunoService.Nome}";

        public static bool Minha(MensagemChat m) => SouDocente ? m.DoDocente : !m.DoDocente && m.Autor == Eu;

        // ---------- identificação das conversas ----------
        public static string IdPrivada(string aluno, string professor) => $"p|{aluno}|{professor}";
        private static string IdGrupo(string turma, string disciplina) => $"t|{turma}|{disciplina}";

        /// <summary>Título e detalhe da conversa para quem tem a sessão iniciada, ou null se não participa nela.</summary>
        private static (bool Grupo, string Titulo, string Detalhe)? Descrever(string id)
        {
            if (SessionService.Current is not { } conta || !(SouDocente || SouAluno) || id.Split('|') is not { Length: 3 } p) return null;
            var turmas = EscolaService.TurmasDe(conta).ToList();

            if (p[0] == "t")
            {
                var turma = turmas.FirstOrDefault(t => t.Id == p[1]);
                var disciplina = turma?.Disciplinas.FirstOrDefault(d => d.Nome == p[2] && (SouAluno || d.Professor == EscolaService.NomeDocente));
                return disciplina is null ? null : (true, $"{turma!.Nome} · {disciplina.Nome}", "Grupo da turma com o professor");
            }
            if (p[0] != "p") return null;
            if (SouDocente)
                return p[2] != EscolaService.NomeDocente || TurmaDoAluno(p[1]) is not { } ta || turmas.All(t => t.Id != ta) ? null
                    : (false, p[1], $"Aluno · {EscolaService.Turma(ta)?.Nome}");
            var disciplinas = turmas.SelectMany(t => t.Disciplinas).Where(d => d.Professor == p[2]).Select(d => d.Nome).Distinct().ToList();
            return p[1] != Eu || disciplinas.Count == 0 ? null : (false, p[2], string.Join(", ", disciplinas));
        }

        /// <summary>Turma do aluno; uma conta real ainda sem inscrição nesta demonstração é tratada como da Turma A, como no resto da app.</summary>
        private static string? TurmaDoAluno(string nome) =>
            InstituicaoService.Alunos.FirstOrDefault(a => a.Nome == nome)?.TurmaId ?? (nome.Length > 0 ? "A" : null);

        private static Conversa? Montar(string id, List<ConversaGuardada> guardadas)
        {
            if (Descrever(id) is not { } d) return null;
            var c = guardadas.FirstOrDefault(x => x.Id == id);
            var visto = c?.Vistos.TryGetValue(Leitor, out var v) == true ? v : DateTime.MinValue;
            return new Conversa(id, d.Grupo, d.Titulo, d.Detalhe, c?.Mensagens.LastOrDefault(),
                c is null ? 0 : Regras.PorLer(c.Mensagens.Where(m => !m.Apagada).Select(m => (m.Quando, Minha(m))), visto));
        }

        // ---------- consultar ----------
        public static Conversa? Obter(string id) => Montar(id, Ler());

        /// <summary>Grupos das turmas e conversas privadas, as mais recentes primeiro. O aluno vê sempre todos os seus professores;
        /// o docente vê os alunos com quem já há mensagens.</summary>
        public static List<Conversa> Conversas()
        {
            if (SessionService.Current is not { } conta || !(SouDocente || SouAluno)) return new();
            var guardadas = Ler();
            var minhas = EscolaService.TurmasDe(conta)
                .SelectMany(t => t.Disciplinas.Select(d => (Turma: t.Id, Disciplina: d)))
                .Where(x => SouAluno ? x.Disciplina.Professor != "Por atribuir" : x.Disciplina.Professor == EscolaService.NomeDocente).ToList();
            var ids = minhas.Select(x => IdGrupo(x.Turma, x.Disciplina.Nome))
                .Concat(SouAluno
                    ? minhas.Select(x => IdPrivada(Eu, x.Disciplina.Professor))
                    : guardadas.Where(c => c.Id.StartsWith("p|") && c.Mensagens.Count > 0).Select(c => c.Id))
                .Distinct();
            return ids.Select(id => Montar(id, guardadas)).OfType<Conversa>()
                .OrderByDescending(c => c.Ultima?.Quando ?? DateTime.MinValue).ThenBy(c => c.Titulo).ToList();
        }

        public static int PorLer => Conversas().Sum(c => c.PorLer);

        public static List<MensagemChat> Mensagens(string id) =>
            Descrever(id) is null ? new() : Ler().FirstOrDefault(c => c.Id == id)?.Mensagens ?? new();

        // ---------- alterar ----------
        private static void Alterar(string id, Action<ConversaGuardada> mudar)
        {
            if (Descrever(id) is null) return;
            var lista = Ler();
            var c = lista.FirstOrDefault(x => x.Id == id);
            if (c is null) lista.Add(c = new ConversaGuardada { Id = id });
            mudar(c);
            Gravar(lista);
        }

        public static void Enviar(string id, string texto)
        {
            texto = texto.Trim();
            if (texto.Length == 0) return;
            if (texto.Length > MaximoCarateres) texto = texto[..MaximoCarateres];
            Alterar(id, c =>
            {
                c.Mensagens.Add(new MensagemChat
                {
                    Id = c.Mensagens.Select(m => m.Id).DefaultIfEmpty(0).Max() + 1,
                    Autor = Eu, DoDocente = SouDocente, Texto = texto, Quando = DateTime.Now
                });
                c.Vistos[Leitor] = DateTime.Now;
            });
        }

        public static void MarcarVista(string id)
        {
            if (Obter(id) is { PorLer: > 0 }) Alterar(id, c => c.Vistos[Leitor] = DateTime.Now);
        }

        /// <summary>Cada pessoa apaga as suas mensagens; o professor modera o grupo e pode apagar qualquer uma.</summary>
        public static bool PodeApagar(string id, MensagemChat m) => !m.Apagada && (Minha(m) || (SouDocente && id.StartsWith("t|")));

        public static void Apagar(string id, int mensagemId) => Alterar(id, c =>
        {
            if (c.Mensagens.FirstOrDefault(m => m.Id == mensagemId) is not { } m || !PodeApagar(id, m)) return;
            m.Texto = string.Empty;
            m.Apagada = true;
        });

        /// <summary>Numa conversa privada, a outra pessoa já leu esta mensagem minha?</summary>
        public static bool Lida(string id, MensagemChat m) =>
            id.StartsWith("p|") && Ler().FirstOrDefault(c => c.Id == id) is { } c
            && c.Vistos.Any(v => v.Key != Leitor && v.Value >= m.Quando);

        // ---------- privacidade ----------

        /// <summary>Apaga as conversas privadas do aluno com sessão iniciada e as suas mensagens nos grupos.</summary>
        public static void ApagarDoAluno()
        {
            if (!SouAluno) return;
            var lista = Ler();
            lista.RemoveAll(c => c.Id.StartsWith($"p|{Eu}|"));
            foreach (var c in lista)
            {
                c.Mensagens.RemoveAll(Minha);
                c.Vistos.Remove(Leitor);
            }
            Gravar(lista);
        }

        /// <summary>Para exportar: as conversas privadas completas e, nos grupos, só as minhas mensagens.</summary>
        public static object Exportar() => Conversas().Where(c => c.Ultima is not null).Select(c => new
        {
            c.Titulo,
            Mensagens = Mensagens(c.Id).Where(m => !m.Apagada && (!c.Grupo || Minha(m))).Select(m => new { m.Autor, m.Texto, m.Quando })
        }).ToList();
    }
}
