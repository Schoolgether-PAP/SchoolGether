using System.Text.Json;

namespace schoolgether.Services
{
    public class Professor
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Disciplina { get; set; } = string.Empty;
        public List<string> TurmaIds { get; set; } = new();
        public DateTime Desde { get; set; }
    }

    public class Aluno
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string TurmaId { get; set; } = string.Empty;
        public DateTime Desde { get; set; }
    }

    public class Atividade
    {
        public DateTime Quando { get; set; }
        public string Tipo { get; set; } = string.Empty; // Professores, Alunos, Materiais, Turmas
        public string Texto { get; set; } = string.Empty;
    }

    // Dados da área da instituição (professores e registo de atividade), guardados no dispositivo.
    public static class InstituicaoService
    {
        public static int LimiteContas => PlataformaService.PlanoAtual.Contas;

        private sealed class Estado
        {
            public List<Professor> Professores { get; set; } = new();
            public List<Atividade> Atividades { get; set; } = new();
            public List<Aluno> Alunos { get; set; } = new();
        }

        private static Estado? _estado;

        private static string Ficheiro => Path.Combine(FileSystem.AppDataDirectory, "instituicao.json");

        private static Estado Dados => _estado ??= Carregar();

        public static IReadOnlyList<Professor> Professores => Dados.Professores;

        public static IEnumerable<Atividade> Atividades => Dados.Atividades.OrderByDescending(a => a.Quando);

        public static IReadOnlyList<Aluno> Alunos => Dados.Alunos;

        public static int TotalAlunos => Dados.Alunos.Count;

        public static int AlunosNaTurma(string turmaId) => Dados.Alunos.Count(a => a.TurmaId == turmaId);

        public static Aluno? Aluno(int id) => Dados.Alunos.FirstOrDefault(a => a.Id == id);

        public static bool EmailAlunoEmUso(string email, int ignorarId) =>
            Dados.Alunos.Any(a => a.Id != ignorarId && string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));

        public static void GuardarAluno(Aluno aluno, string? turmaAnterior)
        {
            var turma = EscolaService.Turma(aluno.TurmaId)?.Nome ?? aluno.TurmaId;
            if (aluno.Id == 0)
            {
                aluno.Id = Dados.Alunos.Count == 0 ? 1 : Dados.Alunos.Max(a => a.Id) + 1;
                aluno.Desde = DateTime.Now;
                Dados.Alunos.Add(aluno);
                Registar("Alunos", $"Inscreveu o aluno {aluno.Nome} na {turma}");
            }
            else if (turmaAnterior is not null && turmaAnterior != aluno.TurmaId)
            {
                Registar("Alunos", $"Mudou {aluno.Nome} da {EscolaService.Turma(turmaAnterior)?.Nome} para a {turma}");
            }
            else
            {
                Registar("Alunos", $"Atualizou os dados de {aluno.Nome}");
            }

            Gravar();
        }

        public static void RemoverAluno(int id)
        {
            if (Aluno(id) is not { } a)
                return;

            Dados.Alunos.Remove(a);
            Registar("Alunos", $"Removeu o aluno {a.Nome} da {EscolaService.Turma(a.TurmaId)?.Nome}");
            Gravar();
        }

        private static List<Aluno> AlunosDeExemplo()
        {
            var nomes = new[]
            {
                "Aluno de Exemplo", "Beatriz Lopes", "Diogo Martins", "Eva Santos", "Filipe Pires", "Graça Moreira", "Hugo Teixeira", "Inês Carvalho",
                "João Antunes", "Kátia Neves", "Leonor Sousa", "Miguel Ramos", "Nádia Cruz", "Óscar Faria", "Patrícia Gomes", "Quintino Lima",
                "Rita Azevedo", "Sérgio Mendes", "Tânia Vaz", "Ulisses Brito", "Vera Campos", "Xavier Pinto", "Yara Duarte", "Zé Monteiro",
                "Ana Ribeiro", "Bruno Faria", "Carla Nunes", "Daniel Rocha", "Elisa Matos", "Fábio Cunha", "Gonçalo Reis", "Helena Dias",
                "Igor Lopes", "Joana Pinto", "Luís Costa", "Marta Silva", "Nuno Alves", "Olga Correia", "Pedro Moura", "Raquel Sá",
                "Samuel Vieira", "Teresa Gil", "Vasco Leite", "Wanda Freitas", "Alice Barros", "Bernardo Lima", "Clara Fonseca", "Duarte Melo",
                "Ema Coelho", "Francisco Paiva", "Gabriela Rosa", "Henrique Pais", "Isabel Tavares", "Jorge Simões", "Laura Branco", "Mário Calado",
                "Noémia Serra", "Rui Valente"
            };
            var tamanhos = new[] { ("A", 22), ("B", 19), ("C", 17) };
            var lista = new List<Aluno>();
            var i = 0;
            foreach (var (turma, quantos) in tamanhos)
                for (var k = 0; k < quantos; k++, i++)
                {
                    var nome = nomes[i];
                    var email = i == 0 ? "aluno@exemplo.test"
                        : new string(nome.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)
                            .Where(c => char.IsLetter(c) && c < 128 || c == ' ').ToArray()).Replace(' ', '.') + "@exemplo.test";
                    lista.Add(new Aluno { Id = i + 1, Nome = nome, Email = email, TurmaId = turma, Desde = new DateTime(2026, 9, 15) });
                }
            return lista;
        }

        // professores + alunos + a conta da instituição
        public static int ContasUsadas => Professores.Count + TotalAlunos + 1;

        public static Professor? Professor(int id) => Dados.Professores.FirstOrDefault(p => p.Id == id);

        public static IEnumerable<Professor> ProfessoresDa(string turmaId) => Dados.Professores.Where(p => p.TurmaIds.Contains(turmaId));

        public static bool EmailEmUso(string email, int ignorarId) =>
            Dados.Professores.Any(p => p.Id != ignorarId && string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase));

        public static void Guardar(Professor professor)
        {
            var turmas = string.Join(", ", professor.TurmaIds.Select(id => EscolaService.Turma(id)?.Nome ?? id));
            var semTurmas = professor.TurmaIds.Count == 0 ? "sem turmas atribuídas" : turmas;

            if (professor.Id == 0)
            {
                professor.Id = Dados.Professores.Count == 0 ? 1 : Dados.Professores.Max(p => p.Id) + 1;
                professor.Desde = DateTime.Now;
                Dados.Professores.Add(professor);
                Registar("Professores", $"Adicionou o professor {professor.Nome} ({professor.Disciplina}) · {semTurmas}");
            }
            else
            {
                Registar("Turmas", $"Atualizou {professor.Nome}: {semTurmas}");
            }

            Gravar();
        }

        public static void Remover(int id)
        {
            if (Professor(id) is not { } p)
                return;

            Dados.Professores.Remove(p);
            Registar("Professores", $"Removeu o professor {p.Nome}");
            Gravar();
        }

        public static void Registar(string tipo, string texto)
        {
            Dados.Atividades.Add(new Atividade { Quando = DateTime.Now, Tipo = tipo, Texto = texto });
            Gravar();
        }

        public static string QuandoTexto(DateTime quando)
        {
            var diferenca = DateTime.Now - quando;
            if (diferenca < TimeSpan.FromMinutes(1)) return "agora mesmo";
            if (diferenca < TimeSpan.FromHours(1)) return $"há {(int)diferenca.TotalMinutes} min";
            if (diferenca < TimeSpan.FromHours(24)) return $"há {(int)diferenca.TotalHours} h";
            var dias = (DateTime.Today - quando.Date).Days;
            return dias <= 1 ? "ontem" : dias < 30 ? $"há {dias} dias" : quando.ToString("dd/MM/yyyy");
        }

        private static void Gravar() => File.WriteAllText(Ficheiro, JsonSerializer.Serialize(Dados));

        private static Estado Carregar()
        {
            try
            {
                if (File.Exists(Ficheiro) && JsonSerializer.Deserialize<Estado>(File.ReadAllText(Ficheiro)) is { } e)
                {
                    if (e.Alunos.Count == 0) e.Alunos = AlunosDeExemplo();
                    return e;
                }
            }
            catch (JsonException)
            {
                // ficheiro estragado: volta aos exemplos
            }

            var agora = DateTime.Now;
            return new Estado
            {
                Alunos = AlunosDeExemplo(),
                Professores = new()
                {
                    new() { Id = 1, Nome = EscolaService.NomeDocente, Email = "docente@exemplo.test", Disciplina = "Programação", TurmaIds = new() { "A", "B" }, Desde = new(2026, 9, 1) },
                    new() { Id = 2, Nome = "Helena Costa", Email = "helena.costa@exemplo.test", Disciplina = "Português", TurmaIds = new() { "A" }, Desde = new(2026, 9, 1) },
                    new() { Id = 3, Nome = "Nuno Ferreira", Email = "nuno.ferreira@exemplo.test", Disciplina = "Matemática", TurmaIds = new() { "A", "C" }, Desde = new(2026, 9, 3) },
                    new() { Id = 4, Nome = "Ana Rocha", Email = "ana.rocha@exemplo.test", Disciplina = "Inglês", TurmaIds = new() { "B" }, Desde = new(2026, 9, 10) }
                },
                Atividades = new()
                {
                    new() { Quando = agora.AddMinutes(-35), Tipo = "Materiais", Texto = "Docente de Exemplo publicou \"Introdução às variáveis\" (Turma A)" },
                    new() { Quando = agora.AddHours(-5), Tipo = "Materiais", Texto = "Nuno Ferreira partilhou \"Ficha de funções\" (Turma A)" },
                    new() { Quando = agora.AddDays(-1), Tipo = "Turmas", Texto = "Atribuiu Nuno Ferreira à Turma C" },
                    new() { Quando = agora.AddDays(-3), Tipo = "Professores", Texto = "Adicionou a professora Ana Rocha (Inglês) · Turma B" },
                    new() { Quando = agora.AddDays(-6), Tipo = "Turmas", Texto = "Criou a Turma C (12.º ano) com 17 alunos" },
                    new() { Quando = agora.AddDays(-12), Tipo = "Materiais", Texto = "Helena Costa partilhou \"Guião de leitura\" (Turma A)" }
                }
            };
        }
    }
}
