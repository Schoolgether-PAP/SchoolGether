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
            try { return Cofre.Ler(chave) is { Length: > 0 } t ? JsonSerializer.Deserialize<T>(t) ?? vazio : vazio; }
            catch (JsonException) { return vazio; }
        }

        private static void Gravar<T>(string chave, T valor) => Cofre.Gravar(chave, JsonSerializer.Serialize(valor));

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
            InstituicaoService.Registar("Turmas", $"{EscolaService.NomeDocenteAtual} criou o trabalho \"{novo.Titulo}\" para a turma {novo.TurmaId}");
            return novo;
        }

        /// <summary>Guarda as alterações de um trabalho criado na app (mesmo id).</summary>
        public static void Atualizar(TrabalhoCriado editado)
        {
            var lista = Criados;
            var i = lista.FindIndex(c => c.Id == editado.Id);
            if (i < 0) return;
            lista[i] = editado;
            Gravar(CriadosKey, lista);
            if (editado.Perguntas.Count > 0) TarefasService.Perguntas[editado.Id] = editado.Perguntas.ToArray();
            else TarefasService.Perguntas.Remove(editado.Id);
            InstituicaoService.Registar("Turmas", $"{EscolaService.NomeDocenteAtual} editou o trabalho \"{editado.Titulo}\" (turma {editado.TurmaId})");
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

        // ---- comentários do professor a um trabalho de um aluno ----
        private const string ComentariosKey = "comentarios_professor";

        public static string? Comentario(int trabalhoId, string aluno) =>
            Ler(ComentariosKey, new Dictionary<string, string>()).TryGetValue(Chave(trabalhoId, aluno), out var c) ? c : null;

        public static void Comentar(int trabalhoId, string aluno, string? texto)
        {
            var todos = Ler(ComentariosKey, new Dictionary<string, string>());
            if (string.IsNullOrWhiteSpace(texto)) todos.Remove(Chave(trabalhoId, aluno));
            else todos[Chave(trabalhoId, aluno)] = texto.Trim();
            Gravar(ComentariosKey, todos);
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

            // a conta de demonstração (turma A): dados verdadeiros deste telemóvel
            if (t.TurmaId == "A")
            {
                var demo = AuthService.Aluno.Nome;
                var sub = TarefasService.SubmissaoDe(t.Id);
                var entregou = sub is not null || EscolaService.Entregues.Contains(t.Id);
                lista.Add(new EntregaAluno(demo, entregou, sub is not null ? TarefasService.Nota(sub) : NotaManual(t.Id, demo), sub, true));
            }

            // o aluno de demonstração também está na lista da escola: não o contar duas vezes
            foreach (var a in InstituicaoService.Alunos.Where(a => a.TurmaId == t.TurmaId && !(t.TurmaId == "A" && a.Nome == AuthService.Aluno.Nome)))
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

        public static void PublicarAviso(string texto, string autor, string? turma = null)
        {
            var lista = AvisosPublicados;
            lista.Add(new EscolaService.Aviso(texto, DateTime.Now, turma, autor));
            Gravar(AvisosKey, lista);
            InstituicaoService.Registar("Turmas", $"{autor} publicou um aviso {(turma is null ? "para todas as turmas" : $"para a turma {turma}")}");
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

        // ---- alunos de uma turma, vistos pelo docente ----

        /// <summary>Trabalhos do docente numa turma, por data de entrega.</summary>
        public static List<EscolaService.Trabalho> TrabalhosDaTurma(string turmaId) =>
            TrabalhosDoDocente().Where(t => t.TurmaId == turmaId).ToList();

        /// <summary>Todas as entregas da turma: um par (trabalho, entregas dos alunos) por trabalho.</summary>
        /// <param name="todasDisciplinas">true = todos os trabalhos da turma (visão da direção), não só os do docente.</param>
        public static List<(EscolaService.Trabalho Trabalho, List<EntregaAluno> Entregas)> EntregasDaTurma(string turmaId, bool todasDisciplinas = false) =>
            (todasDisciplinas ? EscolaService.Trabalhos.Where(t => t.TurmaId == turmaId).ToList() : TrabalhosDaTurma(turmaId))
                .Select(t => (t, Entregas(t))).ToList();

        public static string EmailDe(string nome) =>
            nome == AuthService.Aluno.Nome ? AuthService.Aluno.Email
            : InstituicaoService.Alunos.FirstOrDefault(a => a.Nome == nome)?.Email ?? string.Empty;

        private static bool EmFalta(EscolaService.Trabalho t, EntregaAluno? e) =>
            e is not { Entregou: true } && t.Entrega is { } d && d < DateTime.Now;

        /// <summary>Resumo de cada aluno da turma, do que precisa de mais ajuda para o que precisa de menos.</summary>
        public static List<AlunoResumo> ResumoDaTurma(string turmaId, bool todasDisciplinas = false)
        {
            var dados = EntregasDaTurma(turmaId, todasDisciplinas);
            var nomes = InstituicaoService.Alunos.Where(a => a.TurmaId == turmaId).Select(a => a.Nome).ToList();
            if (turmaId == "A" && !nomes.Contains(AuthService.Aluno.Nome)) nomes.Insert(0, AuthService.Aluno.Nome);

            return nomes.Select(nome =>
            {
                var meus = dados.Select(d => (d.Trabalho, Entrega: d.Entregas.FirstOrDefault(e => e.Nome == nome))).ToList();
                var notas = meus.Where(m => m.Entrega?.Nota is not null).Select(m => m.Entrega!.Nota!.Value);
                return new AlunoResumo(nome, turmaId, EmailDe(nome), EscolaService.Media(notas),
                    meus.Count(m => m.Entrega?.Entregou == true), meus.Count, meus.Count(m => EmFalta(m.Trabalho, m.Entrega)),
                    nome == AuthService.Aluno.Nome);
            })
            .OrderByDescending(a => a.EmRisco).ThenBy(a => a.Media ?? 99).ThenBy(a => a.Nome)
            .ToList();
        }

        /// <summary>Ficha de um aluno: cada trabalho do docente na turma, com a entrega (ou nada) e se está em falta.</summary>
        public static List<(EscolaService.Trabalho Trabalho, EntregaAluno? Entrega, bool EmFalta)> Ficha(string nome, string turmaId) =>
            EntregasDaTurma(turmaId)
                .Select(d => { var e = d.Entregas.FirstOrDefault(x => x.Nome == nome); return (d.Trabalho, e, EmFalta(d.Trabalho, e)); })
                .ToList();

        // ---- propostas de eventos (o docente propõe, a direção aprova) ----
        private const string PropostasKey = "eventos_propostos";

        public static List<PropostaEvento> Propostas => Ler(PropostasKey, new List<PropostaEvento>());

        public static List<PropostaEvento> PropostasPendentes => Propostas.Where(p => p.Estado == EstadoProposta.Pendente).OrderBy(p => p.Inicio).ToList();

        public static IEnumerable<Models.Evento> EventosAprovados =>
            Propostas.Where(p => p.Estado == EstadoProposta.Aprovada)
                .Select(p => new Models.Evento(1000 + p.Id, p.Inicio, p.Fim, p.Titulo, p.Local, $"{p.Descricao}\n\nProposto por {p.Autor}.", true));

        public static void Propor(PropostaEvento p)
        {
            var lista = Propostas;
            p.Id = lista.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;
            p.Estado = EstadoProposta.Pendente;
            p.Criada = DateTime.Now;
            lista.Add(p);
            Gravar(PropostasKey, lista);
            InstituicaoService.Registar("Turmas", $"{p.Autor} propôs o evento \"{p.Titulo}\" para {p.Inicio:dd/MM}");
        }

        public static void Decidir(int id, bool aprovar, string? motivo = null)
        {
            var lista = Propostas;
            if (lista.FirstOrDefault(p => p.Id == id) is not { } p) return;
            p.Estado = aprovar ? EstadoProposta.Aprovada : EstadoProposta.Recusada;
            p.Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
            Gravar(PropostasKey, lista);
            InstituicaoService.Registar("Turmas", $"A direção {(aprovar ? "aprovou" : "recusou")} o evento \"{p.Titulo}\"");
        }

        public static void CancelarProposta(int id) => Gravar(PropostasKey, Propostas.Where(p => p.Id != id).ToList());
    }

    /// <summary>Resumo de um aluno numa turma, visto pelo docente.</summary>
    public record AlunoResumo(string Nome, string TurmaId, string Email, double? Media, int Entregues, int Total, int EmFalta, bool EstaConta)
    {
        /// <summary>Precisa de atenção: média negativa ou dois ou mais trabalhos em falta.</summary>
        public bool EmRisco => Regras.EmRisco(Media, EmFalta);
    }

    public enum EstadoProposta { Pendente, Aprovada, Recusada }

    /// <summary>Evento proposto por um docente, à espera de aprovação da direção.</summary>
    public class PropostaEvento
    {
        public int Id { get; set; }
        public DateTime Inicio { get; set; }
        public DateTime Fim { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Local { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public EstadoProposta Estado { get; set; }
        public string? Motivo { get; set; }
        public DateTime Criada { get; set; }
    }
}
