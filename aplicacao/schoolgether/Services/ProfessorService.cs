using System.Text.Json;

namespace schoolgether.Services
{
    /// <summary>Trabalho criado por um professor dentro da app (com ou sem perguntas).</summary>
    public class TrabalhoCriado
    {
        public int Id { get; set; }
        public string TurmaId { get; set; } = string.Empty;
        public string Disciplina { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public DateTime? Entrega { get; set; }
        public List<Pergunta> Perguntas { get; set; } = new();

        public EscolaService.Trabalho ComoTrabalho() => new(Id, TurmaId, Disciplina, Titulo, Descricao, Entrega);
    }

    /// <summary>Estado de um aluno num trabalho, visto pelo professor.</summary>
    public record EntregaAluno(string Nome, bool Entregou, double? Nota, Submissao? Submissao, bool EstaConta);

    // Lado do professor: trabalhos criados, entregas da turma, notas dadas, avisos e códigos de acesso.
    // Sem servidor, as entregas dos outros alunos da turma são simuladas de forma fixa (sempre iguais),
    // e a conta de aluno de demonstração usa as respostas verdadeiras guardadas neste telemóvel.
    public static class ProfessorService
    {
        private const string CriadosKey = "trabalhos_criados";
        private const string NotasKey = "notas_manuais";
        private const string AvisosKey = "avisos_publicados";
        private const string CodigoPrefixo = "codigo_opcional_";

        private static T Ler<T>(string chave, T vazio)
        {
            try { return JsonSerializer.Deserialize<T>(Preferences.Default.Get(chave, string.Empty)) ?? vazio; }
            catch (JsonException) { return vazio; }
        }

        private static void Gravar<T>(string chave, T valor) => Preferences.Default.Set(chave, JsonSerializer.Serialize(valor));

        // ---- trabalhos criados ----
        public static List<TrabalhoCriado> Criados => Ler(CriadosKey, new List<TrabalhoCriado>());

        public static TrabalhoCriado Criar(TrabalhoCriado novo)
        {
            var lista = Criados;
            novo.Id = Math.Max(100, lista.Select(c => c.Id).DefaultIfEmpty(99).Max() + 1);
            lista.Add(novo);
            Gravar(CriadosKey, lista);
            if (novo.Perguntas.Count > 0)
                TarefasService.Perguntas[novo.Id] = novo.Perguntas.ToArray();
            InstituicaoService.Registar("Turmas", $"{EscolaService.NomeDocente} criou o trabalho \"{novo.Titulo}\" para a turma {novo.TurmaId}");
            return novo;
        }

        public static void ApagarCriado(int id)
        {
            Gravar(CriadosKey, Criados.Where(c => c.Id != id).ToList());
            TarefasService.Perguntas.Remove(id);
        }

        /// <summary>Trabalhos das disciplinas que o docente de demonstração ensina.</summary>
        public static List<EscolaService.Trabalho> TrabalhosDoDocente() =>
            EscolaService.Trabalhos
                .Where(t => EscolaService.Turma(t.TurmaId)?.Disciplinas.Any(d => d.Nome == t.Disciplina && d.Professor == EscolaService.NomeDocente) == true)
                .OrderBy(t => t.Entrega ?? DateTime.MaxValue)
                .ToList();

        // ---- notas dadas pelo professor (trabalhos sem perguntas) ----
        private static string Chave(int trabalhoId, string aluno) => $"{trabalhoId}|{aluno}";

        public static double? NotaManual(int trabalhoId, string aluno) =>
            Ler(NotasKey, new Dictionary<string, double>()).TryGetValue(Chave(trabalhoId, aluno), out var n) ? n : null;

        public static void DarNota(int trabalhoId, string aluno, double nota)
        {
            var notas = Ler(NotasKey, new Dictionary<string, double>());
            notas[Chave(trabalhoId, aluno)] = nota;
            Gravar(NotasKey, notas);
        }

        // ---- entregas da turma ----
        private static int Sorte(params int[] valores)
        {
            unchecked
            {
                var h = 17;
                foreach (var v in valores) h = h * 31 + v;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return Math.Abs(h % 100);
            }
        }

        public static List<EntregaAluno> Entregas(EscolaService.Trabalho t)
        {
            var perguntas = TarefasService.Perguntas.GetValueOrDefault(t.Id);
            var lista = new List<EntregaAluno>();

            // a conta de demonstração: dados verdadeiros deste telemóvel
            var demo = AuthService.Aluno.Nome;
            var sub = TarefasService.SubmissaoDe(t.Id);
            var entregou = sub is not null || EscolaService.Entregues.Contains(t.Id);
            lista.Add(new EntregaAluno(demo, entregou, sub is not null ? TarefasService.Nota(sub) : NotaManual(t.Id, demo), sub, true));

            foreach (var a in InstituicaoService.Alunos.Where(a => a.TurmaId == t.TurmaId))
            {
                var prazoPassou = t.Entrega is { } d && d < DateTime.Now;
                var entregue = Sorte(t.Id, a.Id) < (prazoPassou ? 90 : 60);
                Submissao? s = null;
                if (entregue && perguntas is not null)
                {
                    var jeito = 45 + Sorte(a.Id, 7) / 2; // cada aluno tem o seu "jeito" (45–94%)
                    s = new Submissao
                    {
                        TrabalhoId = t.Id,
                        Enviado = (t.Entrega ?? DateTime.Now).AddHours(-Sorte(t.Id, a.Id, 3)),
                        Respostas = perguntas.Select((p, i) => Sorte(t.Id, a.Id, i, 11) < jeito ? p.Correta : (p.Correta + 1) % p.Opcoes.Length).ToArray()
                    };
                }
                var nota = s is not null ? TarefasService.Nota(s) : entregue ? NotaManual(t.Id, a.Nome) : null;
                lista.Add(new EntregaAluno(a.Nome, entregue, nota, s, false));
            }
            return lista;
        }

        /// <summary>Resultados por tema somando todas as entregas da turma (do mais fraco para o mais forte).</summary>
        public static List<ResultadoTema> TemasDaTurma(IEnumerable<EntregaAluno> entregas) =>
            entregas.Where(e => e.Submissao is not null)
                .SelectMany(e => TarefasService.PorTema(e.Submissao!))
                .GroupBy(r => r.Tema)
                .Select(g => new ResultadoTema(g.Key, g.Sum(r => r.Certas), g.Sum(r => r.Total)))
                .OrderBy(r => r.Percentagem)
                .ToList();

        // ---- avisos ----
        public static List<EscolaService.Aviso> AvisosPublicados => Ler(AvisosKey, new List<EscolaService.Aviso>());

        public static void PublicarAviso(string texto, string autor)
        {
            var lista = AvisosPublicados;
            lista.Add(new EscolaService.Aviso(texto, DateTime.Now));
            Gravar(AvisosKey, lista);
            InstituicaoService.Registar("Turmas", $"{autor} publicou um aviso");
        }

        public static void ApagarAviso(EscolaService.Aviso aviso) =>
            Gravar(AvisosKey, AvisosPublicados.Where(a => a != aviso).ToList());

        // ---- disciplinas opcionais: código e membros ----
        public static string CodigoAtual(string disciplina, string original) => Preferences.Default.Get(CodigoPrefixo + disciplina, original);

        public static string NovoCodigo(string disciplina)
        {
            const string letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var codigo = new string(Enumerable.Range(0, 6).Select(_ => letras[Random.Shared.Next(letras.Length)]).ToArray());
            Preferences.Default.Set(CodigoPrefixo + disciplina, codigo);
            InstituicaoService.Registar("Turmas", $"Novo código de acesso para {disciplina}");
            return codigo;
        }

        public static List<string> Membros(string disciplina)
        {
            var membros = InstituicaoService.Alunos
                .Where(a => Sorte(a.Id, disciplina.Length, disciplina[0]) < 8)
                .Select(a => $"{a.Nome} · turma {a.TurmaId}")
                .ToList();
            if (TarefasService.Extras.Contains(disciplina))
                membros.Insert(0, $"{AuthService.Aluno.Nome} · turma A");
            return membros;
        }
    }
}
