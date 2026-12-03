using System.Globalization;
using System.Text.Json;
using schoolgether.Models;

namespace schoolgether.Services
{
    // Dados de demonstração da "Escola de Exemplo". Os materiais ficam guardados num ficheiro no
    // dispositivo, para o que o docente cria ou publica continuar lá depois de fechar a app.
    public static class EscolaService
    {
        public static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

        public const string Instituicao = "Escola de Exemplo";
        public const string AnoLetivoAtual = "2026/2027";
        public const string NomeDocente = "Docente de Exemplo";

        /// <summary>Nome a mostrar para o docente com sessão iniciada: numa conta real (API) é o nome da pessoa;
        /// <see cref="NomeDocente"/> continua a ser só a chave dos dados de demonstração.</summary>
        public static string NomeDocenteAtual => SessionService.Current is { Role: "docente" } c && !string.IsNullOrWhiteSpace(c.Nome) ? c.Nome : NomeDocente;

        /// <summary>Troca a chave «Docente de Exemplo» pelo nome verdadeiro do docente com sessão iniciada.</summary>
        public static string Mostrar(string professor) => professor == NomeDocente ? NomeDocenteAtual : professor;

        public static readonly Turma[] Turmas =
        {
            new("A", "Turma A", "Curso Profissional de Exemplo", "10.º ano", AnoLetivoAtual,
                new[] { new Disciplina("Programação", NomeDocente), new Disciplina("Português", "Helena Costa"), new Disciplina("Matemática", "Nuno Ferreira") }, 22),
            new("B", "Turma B", "Curso Profissional de Exemplo", "11.º ano", AnoLetivoAtual,
                new[] { new Disciplina("Programação", NomeDocente), new Disciplina("Inglês", "Ana Rocha") }, 19),
            new("C", "Turma C", "Curso Profissional de Exemplo", "12.º ano", AnoLetivoAtual,
                new[] { new Disciplina("Matemática", "Nuno Ferreira"), new Disciplina("Projeto", "Por atribuir") }, 17)
        };

        private static readonly Evento[] _eventos =
        {
            new(1, new(2026, 11, 27, 15, 0, 0), new(2026, 11, 27, 16, 30, 0), "Reunião de turma", "Sala 12", "Balanço do 1.º período com o diretor de turma.", true),
            new(2, new(2026, 12, 2, 10, 0, 0), new(2026, 12, 2, 11, 0, 0), "Sessão de apresentação", "Sala de exemplo", "Apresentação da plataforma às turmas do 10.º ano.", true),
            new(3, new(2026, 12, 9, 14, 30, 0), new(2026, 12, 9, 16, 0, 0), "Visita de estudo", "Local a definir", "Traz a autorização assinada pelo encarregado de educação.", true),
            new(4, new(2026, 12, 17, 9, 0, 0), new(2026, 12, 17, 10, 30, 0), "Apresentação de projetos", "Auditório de exemplo", "Cada grupo tem 10 minutos para apresentar o projeto de Programação.", true),
            new(5, new(2027, 1, 4, 8, 30, 0), new(2027, 1, 4, 9, 0, 0), "Início do 2.º período", "Escola de Exemplo", "Regresso às aulas.", true)
        };

        // Notas do aluno de exemplo (Turma A)
        public static readonly Nota[] Notas =
        {
            new("Programação", "Teste", 15.5, new(2026, 10, 14)),
            new("Programação", "Trabalho", 17, new(2026, 11, 4)),
            new("Português", "Teste", 13, new(2026, 10, 20)),
            new("Português", "Participação", 14.5, new(2026, 11, 10)),
            new("Matemática", "Teste", 12.5, new(2026, 10, 28))
        };

        public static readonly Objetivo[] Objetivos =
        {
            new("Entregar todos os trabalhos a tempo", 70),
            new("Média de 15 a Programação", 90),
            new("Ler 4 livros este período", 50),
            new("Participar em 10 aulas", 40)
        };

        public record Trabalho(int Id, string TurmaId, string Disciplina, string Titulo, string Descricao, DateTime? Entrega);

        /// <summary>Aviso da escola. <c>Turma</c> nulo = para todas as turmas.</summary>
        public record Aviso(string Texto, DateTime Quando, string? Turma = null, string? Autor = null);

        private static readonly Trabalho[] _trabalhos =
        {
            new(1, "A", "Programação", "Exercícios de ciclos", "Resolve os 5 exercícios do material \"Ciclos: primeiros exercícios\".", new(2026, 11, 27, 23, 59, 0)),
            new(2, "A", "Português", "Resumo do capítulo 3", "Uma página, com as ideias principais e a tua opinião.", new(2026, 12, 1, 9, 0, 0)),
            new(3, "A", "Matemática", "Ficha de funções afins", "Exercícios 1 a 8 da ficha.", new(2026, 11, 24, 9, 0, 0)),
            new(4, "A", "Programação", "Projeto: calculadora", "Em grupo: calculadora simples com menu. Apresentação a 17/12.", new(2026, 12, 15, 23, 59, 0)),
            new(5, "A", "Português", "Leitura orientada", "Ler os capítulos 4 e 5 para a discussão em grupo.", null)
        };

        private static readonly Aviso[] _avisos =
        {
            new("A visita de estudo de 9 de dezembro precisa da autorização assinada até sexta-feira.", new(2026, 11, 25, 10, 0, 0)),
            new("A biblioteca fecha mais cedo na quinta-feira, às 16h.", new(2026, 11, 23, 15, 0, 0)),
            new("As notas do 1.º período saem a 18 de dezembro.", new(2026, 11, 20, 9, 0, 0))
        };

        public static Trabalho[] Trabalhos => _trabalhos.Concat(ProfessorService.Criados.Select(c => c.ComoTrabalho())).ToArray();

        /// <summary>Trabalhos da turma do aluno de demonstração (turma A).</summary>
        public static Trabalho[] TrabalhosDoAluno => Trabalhos.Where(t => t.TurmaId == "A").ToArray();

        public static Aviso[] Avisos => _avisos.Concat(ProfessorService.AvisosPublicados).ToArray();

        /// <summary>Avisos que o aluno de demonstração (turma A) vê: os gerais e os da sua turma.</summary>
        public static Aviso[] AvisosDoAluno => Avisos.Where(a => a.Turma is null || a.Turma == "A").ToArray();

        /// <summary>Eventos publicados: os da escola e as propostas dos docentes já aprovadas.</summary>
        public static Evento[] Eventos => _eventos.Concat(ProfessorService.EventosAprovados).ToArray();

        private const string EntreguesKey = "trabalhos_entregues";

        public static HashSet<int> Entregues =>
            Preferences.Default.Get(AlunoService.Chave(EntreguesKey), string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet();

        public static void AlternarEntregue(int id)
        {
            var e = Entregues;
            if (!e.Remove(id)) e.Add(id);
            Preferences.Default.Set(AlunoService.Chave(EntreguesKey), string.Join(',', e));
        }

        // "em 2 dias", "amanhã", "hoje", "atrasado há 1 dia"; urgente se faltar menos de 48 h ou estiver atrasado
        public static (string Texto, bool Urgente) Prazo(DateTime? entrega)
        {
            if (entrega is not { } data) return ("Sem data", false);
            var falta = data - DateTime.Now;
            var dias = (data.Date - DateTime.Today).Days;
            if (falta < TimeSpan.Zero)
            {
                var atraso = Math.Max(1, -dias);
                return (dias == 0 ? "atrasado hoje" : $"atrasado há {atraso} {(atraso == 1 ? "dia" : "dias")}", true);
            }
            return dias switch { 0 => ("hoje", true), 1 => ("amanhã", true), _ => ($"em {dias} dias", falta < TimeSpan.FromHours(48)) };
        }

        private static List<MaterialEscolar>? _materiais;

        private static string Ficheiro => Path.Combine(FileSystem.AppDataDirectory, "materiais.json");

        public static IReadOnlyList<MaterialEscolar> Materiais => _materiais ??= Carregar();

        public static string[] AnosLetivos => Materiais.Select(m => m.AnoLetivo).Append(AnoLetivoAtual).Distinct().OrderByDescending(a => a).ToArray();

        public static Turma? Turma(string id) => Turmas.FirstOrDefault(t => t.Id == id);

        public static IEnumerable<Turma> TurmasDe(Conta conta) => conta.Role == "docente"
            ? Turmas.Where(t => t.Disciplinas.Any(d => d.Professor == NomeDocente))
            : Turmas.Where(t => t.Id == "A");

        public static MaterialEscolar? Material(int id) => Materiais.FirstOrDefault(m => m.Id == id);

        public static void AlternarPublicado(int id)
        {
            if (Material(id) is { } m)
            {
                m.Publicado = !m.Publicado;
                Guardar();
                InstituicaoService.Registar("Materiais", $"{Mostrar(m.Autor)} {(m.Publicado ? "publicou" : "passou a rascunho")} \"{m.Titulo}\" ({Turma(m.TurmaId)?.Nome})");
            }
        }

        public static void Apagar(int id)
        {
            _materiais?.RemoveAll(m => m.Id == id);
            Guardar();
        }

        public static void Adicionar(MaterialEscolar material)
        {
            var lista = (List<MaterialEscolar>)Materiais;
            material.Id = lista.Count == 0 ? 1 : lista.Max(m => m.Id) + 1;
            material.CriadoEm = DateTime.Now;
            material.AnoLetivo = AnoLetivoAtual;
            if (string.IsNullOrEmpty(material.Autor)) material.Autor = NomeDocente;
            lista.Add(material);
            InstituicaoService.Registar("Materiais", $"{Mostrar(material.Autor)} criou \"{material.Titulo}\" ({Turma(material.TurmaId)?.Nome})");
            Guardar();
        }

        public static Evento? ProximoEvento() => Eventos.Where(e => e.Fim >= DateTime.Now).OrderBy(e => e.Inicio).FirstOrDefault();

        public static string Formatar(double valor) => valor.ToString("0.#", Pt);

        public static double? Media(IEnumerable<double> valores)
        {
            var lista = valores.ToList();
            return lista.Count == 0 ? null : Math.Round(lista.Average() * 10, MidpointRounding.AwayFromZero) / 10;
        }

        public static string Horas(Evento e) => $"{e.Inicio:HH:mm} – {e.Fim:HH:mm}";

        private static List<MaterialEscolar> Carregar()
        {
            try
            {
                if (File.Exists(Ficheiro))
                    return JsonSerializer.Deserialize<List<MaterialEscolar>>(File.ReadAllText(Ficheiro)) ?? Exemplos();
            }
            catch (JsonException)
            {
                // ficheiro estragado: volta aos exemplos
            }

            return Exemplos();
        }

        private static void Guardar() => File.WriteAllText(Ficheiro, JsonSerializer.Serialize(_materiais));

        private static List<MaterialEscolar> Exemplos() => new()
        {
            Novo(1, "A", "Programação", "Introdução às variáveis", "Lê o resumo e experimenta os três exemplos antes da próxima aula.", "https://example.com/variaveis", true, AnoLetivoAtual, NomeDocente, new(2026, 11, 3)),
            Novo(2, "A", "Programação", "Ciclos: primeiros exercícios", "Cinco exercícios com for e while, do mais simples ao mais difícil.", null, false, AnoLetivoAtual, NomeDocente, new(2026, 11, 20)),
            Novo(3, "A", "Português", "Guião de leitura", "Perguntas para preparar a discussão em grupo.", null, true, AnoLetivoAtual, "Helena Costa", new(2026, 11, 12)),
            Novo(4, "A", "Matemática", "Ficha de funções", "Exercícios de revisão sobre funções afins.", "https://example.com/funcoes", true, AnoLetivoAtual, "Nuno Ferreira", new(2026, 11, 18)),
            Novo(5, "B", "Programação", "Listas e dicionários", "Resumo com exemplos e um desafio no fim.", "https://example.com/listas", true, AnoLetivoAtual, NomeDocente, new(2026, 11, 10)),
            Novo(6, "A", "Programação", "Algoritmos: revisão do ano", "Resumo dos temas do ano anterior.", "https://example.com/revisao", true, "2025/2026", NomeDocente, new(2026, 6, 10))
        };

        private static MaterialEscolar Novo(int id, string turma, string disciplina, string titulo, string descricao, string? ligacao, bool publicado, string ano, string autor, DateTime criado) => new()
        {
            Id = id, TurmaId = turma, Disciplina = disciplina, Titulo = titulo, Descricao = descricao,
            Ligacao = ligacao, Publicado = publicado, AnoLetivo = ano, Autor = autor, CriadoEm = criado
        };
    }
}
