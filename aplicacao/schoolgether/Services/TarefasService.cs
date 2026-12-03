using System.Text.Json;

namespace schoolgether.Services
{
    public record Pergunta(string Tema, string Enunciado, string[] Opcoes, int Correta, string Explicacao);

    public record Dica(string Tema, string ComoMelhorar, string Exemplo, string NaoErrar);

    public record DisciplinaOpcional(string Nome, string Professor, string Codigo, string Descricao);

    public class Submissao
    {
        public int TrabalhoId { get; set; }
        public int[] Respostas { get; set; } = Array.Empty<int>();
        public DateTime Enviado { get; set; }
    }

    public record ResultadoTema(string Tema, int Certas, int Total)
    {
        public double Percentagem => Total == 0 ? 0 : (double)Certas / Total;
    }

    // Trabalhos feitos dentro da app: perguntas, envio, correção e estatísticas por tema.
    public static class TarefasService
    {
        public static readonly Dictionary<int, Pergunta[]> Perguntas = new()
        {
            [1] = new[]
            {
                new Pergunta("Ciclo for", "Quantas vezes é escrito \"Olá\"?\nfor (int i = 0; i < 4; i++) Console.WriteLine(\"Olá\");",
                    new[] { "3 vezes", "4 vezes", "5 vezes", "Nenhuma" }, 1, "i toma os valores 0, 1, 2 e 3: são 4 repetições. A condição i < 4 pára antes do 4."),
                new Pergunta("Ciclo for", "Qual é o último valor de i escrito?\nfor (int i = 1; i <= 10; i += 3) Console.Write(i);",
                    new[] { "9", "10", "7", "12" }, 1, "i vale 1, 4, 7 e 10. Como 10 <= 10 ainda é verdadeiro, o 10 é escrito; o seguinte (13) já não cumpre a condição."),
                new Pergunta("Ciclo while", "O que acontece neste código?\nint x = 5; while (x > 0) { Console.Write(x); }",
                    new[] { "Escreve 54321", "Escreve 5 uma vez", "Ciclo infinito", "Erro de compilação" }, 2, "x nunca muda dentro do ciclo, por isso x > 0 é sempre verdadeiro: o ciclo nunca termina."),
                new Pergunta("Ciclo while", "Que valor tem soma no fim?\nint soma = 0, n = 1; while (n <= 3) { soma += n; n++; }",
                    new[] { "3", "6", "4", "0" }, 1, "soma = 1 + 2 + 3 = 6. O ciclo pára quando n passa a 4."),
                new Pergunta("Condições", "Qual destas condições é verdadeira quando x = 7?",
                    new[] { "x % 2 == 0", "x > 7", "x >= 7 && x < 10", "x == 8 || x < 5" }, 2, "7 >= 7 é verdadeiro e 7 < 10 é verdadeiro, por isso o && dá verdadeiro.")
            },
            [3] = new[]
            {
                new Pergunta("Declive", "Na função f(x) = 3x + 2, qual é o declive?",
                    new[] { "2", "3", "5", "x" }, 1, "Numa função afim f(x) = ax + b, o declive é a = 3."),
                new Pergunta("Ordenada na origem", "Onde é que f(x) = -2x + 4 interseta o eixo dos yy?",
                    new[] { "(0, 4)", "(4, 0)", "(0, -2)", "(2, 0)" }, 0, "A ordenada na origem é b = 4: o ponto é (0, 4)."),
                new Pergunta("Zeros", "Qual é o zero de f(x) = 2x - 6?",
                    new[] { "x = -3", "x = 6", "x = 3", "x = 2" }, 2, "2x - 6 = 0 ⇔ 2x = 6 ⇔ x = 3."),
                new Pergunta("Declive", "Uma reta passa por (0, 1) e (2, 5). Qual é o declive?",
                    new[] { "2", "4", "3", "1/2" }, 0, "Declive = (5 - 1) / (2 - 0) = 4 / 2 = 2.")
            }
        };

        public static readonly Dica[] Dicas =
        {
            new("Ciclo for", "Antes de responder, escreve numa tabela os valores que i vai tomando, passo a passo.",
                "for (int i = 0; i < 3; i++)\n i = 0 → escreve\n i = 1 → escreve\n i = 2 → escreve\n i = 3 → 3 < 3 é falso, pára\nTotal: 3 vezes.",
                "Confirma sempre se a condição usa < ou <=: é aí que costuma estar o erro de \"uma volta a mais\"."),
            new("Ciclo while", "Procura dentro do ciclo a linha que muda a variável da condição. Se não existir, o ciclo é infinito.",
                "int n = 3;\nwhile (n > 0) { n--; }\nA linha n-- faz n chegar a 0, por isso o ciclo termina.",
                "Antes de correr o código, pergunta: \"o que faz a condição ficar falsa?\""),
            new("Condições", "Avalia cada parte da condição em separado e só depois junta com && (as duas) ou || (pelo menos uma).",
                "x = 7: (x >= 7) → verdadeiro; (x < 10) → verdadeiro\nverdadeiro && verdadeiro → verdadeiro",
                "Escreve V ou F por baixo de cada parte antes de decidir."),
            new("Declive", "O declive é o número que multiplica o x, ou (y2 - y1) / (x2 - x1) entre dois pontos.",
                "Pontos (1, 2) e (3, 8):\ndeclive = (8 - 2) / (3 - 1) = 6 / 2 = 3",
                "Mantém a mesma ordem em cima e em baixo: se começas pelo ponto 2 no y, começa pelo ponto 2 no x."),
            new("Ordenada na origem", "É o valor de f(0): substitui x por 0. Na forma ax + b, é o b.",
                "f(x) = 5x - 1 → f(0) = -1 → ponto (0, -1)",
                "O ponto no eixo dos yy tem sempre x = 0: escreve-o como (0, b)."),
            new("Zeros", "Iguala a função a 0 e resolve a equação em x.",
                "f(x) = 4x + 8 = 0 ⇔ 4x = -8 ⇔ x = -2",
                "Quando passas um termo para o outro lado, troca o sinal — confirma no fim substituindo x na função.")
        };

        private static readonly DisciplinaOpcional[] _opcionais =
        {
            new("Robótica", "Docente de Exemplo", "ROBO26", "Clube de robótica com Arduino, à quarta-feira à tarde."),
            new("Francês", "Ana Rocha", "FRAN26", "Língua estrangeira opcional, nível iniciação."),
            new("Educação Física", "Pedro Moura", "EDFI26", "Inscrição para o desporto escolar.")
        };

        public static DisciplinaOpcional[] Opcionais =>
            _opcionais.Select(o => o with { Codigo = ProfessorService.CodigoAtual(o.Nome, o.Codigo) }).ToArray();

        static TarefasService()
        {
            foreach (var c in ProfessorService.Criados.Where(c => c.Perguntas.Count > 0))
                Perguntas[c.Id] = c.Perguntas.ToArray();
        }

        private const string SubmissoesKey = "submissoes";
        private const string ExtrasKey = "disciplinas_extra";

        public static bool TemPerguntas(int trabalhoId) => Perguntas.ContainsKey(trabalhoId);

        public static List<Submissao> Submissoes
        {
            get
            {
                try { return JsonSerializer.Deserialize<List<Submissao>>(Preferences.Default.Get(AlunoService.Chave(SubmissoesKey), "[]")) ?? new(); }
                catch (JsonException) { return new(); }
            }
        }

        public static Submissao? SubmissaoDe(int trabalhoId) => Submissoes.FirstOrDefault(s => s.TrabalhoId == trabalhoId);

        public static void Enviar(int trabalhoId, int[] respostas)
        {
            var lista = Submissoes.Where(s => s.TrabalhoId != trabalhoId).ToList();
            lista.Add(new Submissao { TrabalhoId = trabalhoId, Respostas = respostas, Enviado = DateTime.Now });
            Preferences.Default.Set(AlunoService.Chave(SubmissoesKey), JsonSerializer.Serialize(lista));
            if (!EscolaService.Entregues.Contains(trabalhoId))
                EscolaService.AlternarEntregue(trabalhoId);
        }

        public static int Certas(Submissao s) =>
            Perguntas[s.TrabalhoId].Where((p, i) => i < s.Respostas.Length && s.Respostas[i] == p.Correta).Count();

        public static double Nota(Submissao s) =>
            Math.Round(20.0 * Certas(s) / Perguntas[s.TrabalhoId].Length * 2, MidpointRounding.AwayFromZero) / 2;

        public static List<ResultadoTema> PorTema(Submissao s) =>
            Perguntas[s.TrabalhoId]
                .Select((p, i) => (p.Tema, Certa: i < s.Respostas.Length && s.Respostas[i] == p.Correta))
                .GroupBy(x => x.Tema)
                .Select(g => new ResultadoTema(g.Key, g.Count(x => x.Certa), g.Count()))
                .OrderBy(r => r.Percentagem)
                .ToList();

        // Disciplinas a que o aluno se juntou com código
        public static List<string> Extras =>
            Preferences.Default.Get(ExtrasKey, string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();

        public static void AdicionarExtra(string nome)
        {
            var e = Extras;
            if (!e.Contains(nome)) e.Add(nome);
            Preferences.Default.Set(ExtrasKey, string.Join('|', e));
        }

        public static void RemoverExtra(string nome) =>
            Preferences.Default.Set(ExtrasKey, string.Join('|', Extras.Where(x => x != nome)));
    }
}
