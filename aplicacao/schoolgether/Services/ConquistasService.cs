using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace schoolgether.Services
{
    public record Medalha(string Id, string Emoji, string Nome, string Descricao, bool Ganha, string Progresso);

    public record Competencia(string Nome, string Area, double Dominio, int Evidencias);

    public record Nivel(int Numero, string Nome, int PontosInicio, int PontosFim);

    public record AvaliacaoMaterial(int MaterialId, string Aluno, int Estrelas, string Comentario, DateTime Quando);

    // Progresso do aluno: pontos, níveis, medalhas, sequências de dias, competências e avaliação dos materiais.
    // Os pontos são calculados a partir do que o aluno fez de verdade na app (nada é guardado à parte, para não haver batota).
    public static class ConquistasService
    {
        private const string DiasKey = "dias_ativos";
        private const string AvaliacoesKey = "avaliacoes_materiais";

        private static readonly string[] NomesNiveis = { "Caloiro", "Curioso", "Aplicado", "Explorador", "Estudioso", "Mestre", "Sábio", "Lenda" };

        // ---- sequência de dias ----
        public static void RegistarDiaAtivo()
        {
            var dias = DiasAtivos;
            var hoje = DateTime.Today.ToString("yyyy-MM-dd");
            if (dias.Contains(hoje)) return;
            dias.Add(hoje);
            Preferences.Default.Set(DiasKey, string.Join(',', dias.TakeLast(400)));
        }

        public static List<string> DiasAtivos =>
            Preferences.Default.Get(DiasKey, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

        public static int SequenciaAtual
        {
            get
            {
                var dias = DiasAtivos.ToHashSet();
                var d = DateTime.Today;
                if (!dias.Contains(d.ToString("yyyy-MM-dd"))) d = d.AddDays(-1); // ainda não entrou hoje: conta até ontem
                var n = 0;
                while (dias.Contains(d.ToString("yyyy-MM-dd"))) { n++; d = d.AddDays(-1); }
                return n;
            }
        }

        public static int MelhorSequencia
        {
            get
            {
                var datas = DiasAtivos.Select(s => DateTime.ParseExact(s, "yyyy-MM-dd", null)).OrderBy(x => x).ToList();
                int melhor = 0, atual = 0;
                for (var i = 0; i < datas.Count; i++)
                {
                    atual = i > 0 && (datas[i] - datas[i - 1]).TotalDays == 1 ? atual + 1 : 1;
                    melhor = Math.Max(melhor, atual);
                }
                return melhor;
            }
        }

        // ---- pontos ----
        public static List<(string Motivo, int Pontos)> Pontuacao()
        {
            var lista = new List<(string, int)>();
            var entregues = EscolaService.Entregues.Count;
            if (entregues > 0) lista.Add(($"{entregues} trabalhos entregues", entregues * 50));
            foreach (var s in TarefasService.Submissoes.Where(s => TarefasService.TemPerguntas(s.TrabalhoId)))
            {
                var nota = TarefasService.Nota(s);
                var t = EscolaService.Trabalhos.FirstOrDefault(x => x.Id == s.TrabalhoId);
                lista.Add(($"Nota {EscolaService.Formatar(nota)} em \"{t?.Titulo}\"", (int)(nota * 5)));
            }
            var dias = DiasAtivos.Count;
            if (dias > 0) lista.Add(($"{dias} dias a usar a app", dias * 10));
            if (MelhorSequencia >= 3) lista.Add(($"Sequência de {MelhorSequencia} dias", MelhorSequencia * 15));
            var leituras = OfflineService.TotalLeituras;
            if (leituras > 0) lista.Add(($"{leituras} leituras offline", leituras * 10));
            var avaliacoes = AvaliacoesDe(AuthService.Aluno.Nome).Count;
            if (avaliacoes > 0) lista.Add(($"{avaliacoes} materiais avaliados", avaliacoes * 15));
            var extras = TarefasService.Extras.Count;
            if (extras > 0) lista.Add(($"{extras} disciplinas opcionais", extras * 40));
            return lista;
        }

        public static int Pontos => Pontuacao().Sum(p => p.Pontos);

        public static Nivel NivelDe(int pontos)
        {
            // cada nível pede um pouco mais do que o anterior: 150, 250, 350, ...
            int numero = 1, inicio = 0, passo = 150;
            while (pontos >= inicio + passo && numero < NomesNiveis.Length)
            {
                inicio += passo;
                passo += 100;
                numero++;
            }
            return new Nivel(numero, NomesNiveis[numero - 1], inicio, inicio + passo);
        }

        public static Nivel NivelAtual => NivelDe(Pontos);

        // ---- medalhas ----
        public static List<Medalha> Medalhas()
        {
            var subs = TarefasService.Submissoes.Where(s => TarefasService.TemPerguntas(s.TrabalhoId)).ToList();
            var notas = subs.Select(TarefasService.Nota).ToList();
            var entregues = EscolaService.Entregues.Count;
            var total = EscolaService.TrabalhosDoAluno.Length;
            var seq = MelhorSequencia;
            var leituras = OfflineService.TotalLeituras;
            var avaliacoes = AvaliacoesDe(AuthService.Aluno.Nome).Count;
            var semErros = subs.Any(s => TarefasService.Certas(s) == TarefasService.Perguntas[s.TrabalhoId].Length);

            return new List<Medalha>
            {
                new("primeira", "🚀", "Primeiro passo", "Entrega o primeiro trabalho", entregues >= 1, $"{Math.Min(entregues, 1)}/1"),
                new("emdia", "📬", "Sempre em dia", "Entrega todos os trabalhos", total > 0 && entregues >= total, $"{entregues}/{total}"),
                new("perfeito", "💯", "Sem falhas", "Acerta em todas as perguntas de um trabalho", semErros, semErros ? "1/1" : "0/1"),
                new("excelencia", "🏆", "Excelência", "Tira 17 ou mais num trabalho da app", notas.Any(n => n >= 17), notas.Count == 0 ? "–" : $"melhor: {EscolaService.Formatar(notas.Max())}"),
                new("seq3", "🔥", "Em chamas", "Usa a app 3 dias seguidos", seq >= 3, $"{Math.Min(seq, 3)}/3"),
                new("seq7", "⚡", "Imparável", "Usa a app 7 dias seguidos", seq >= 7, $"{Math.Min(seq, 7)}/7"),
                new("leitor", "📖", "Leitor", "Lê 3 vezes materiais offline", leituras >= 3, $"{Math.Min(leituras, 3)}/3"),
                new("critico", "⭐", "Crítico construtivo", "Avalia 3 materiais", avaliacoes >= 3, $"{Math.Min(avaliacoes, 3)}/3"),
                new("explorador", "🧭", "Explorador", "Junta-te a uma disciplina opcional", TarefasService.Extras.Count > 0, $"{Math.Min(TarefasService.Extras.Count, 1)}/1"),
                new("nivel5", "🎓", "Estudioso", "Chega ao nível 5", NivelAtual.Numero >= 5, $"nível {NivelAtual.Numero}/5")
            };
        }

        /// <summary>Código de verificação de uma credencial (medalha ou nota), igual sempre para o mesmo aluno e conquista.</summary>
        public static string CodigoCredencial(string aluno, string conquista)
        {
            var h = SHA256.HashData(Encoding.UTF8.GetBytes($"schoolgether:credencial:{aluno}:{conquista}"));
            var s = Convert.ToHexString(h)[..12];
            return $"SG-{s[..4]}-{s[4..8]}-{s[8..12]}";
        }

        // ---- competências ----
        public static List<Competencia> Competencias()
        {
            var lista = new List<Competencia>();

            // a partir das respostas dos trabalhos da app (por tema)
            foreach (var g in TarefasService.Submissoes
                         .Where(s => TarefasService.TemPerguntas(s.TrabalhoId))
                         .SelectMany(s => TarefasService.PorTema(s).Select(r => (r, Area: EscolaService.Trabalhos.FirstOrDefault(t => t.Id == s.TrabalhoId)?.Disciplina ?? "")))
                         .GroupBy(x => (x.r.Tema, x.Area)))
            {
                var certas = g.Sum(x => x.r.Certas);
                var totalQ = g.Sum(x => x.r.Total);
                lista.Add(new Competencia(g.Key.Tema, g.Key.Area, (double)certas / totalQ, totalQ));
            }

            // a partir das notas das disciplinas
            foreach (var g in AlunoService.Notas().GroupBy(n => n.Disciplina))
                lista.Add(new Competencia($"{g.Key} (geral)", g.Key, g.Average(n => n.Valor) / 20, g.Count()));

            // competências transversais
            var total = EscolaService.TrabalhosDoAluno.Length;
            if (total > 0)
                lista.Add(new Competencia("Organização e prazos", "Transversal", (double)EscolaService.Entregues.Count / total, total));
            lista.Add(new Competencia("Autonomia no estudo", "Transversal", Math.Min(1, (OfflineService.TotalLeituras + DiasAtivos.Count) / 20.0), OfflineService.TotalLeituras + DiasAtivos.Count));

            return lista.OrderBy(c => c.Area).ThenByDescending(c => c.Dominio).ToList();
        }

        public static string NivelCompetencia(double d) => d switch { >= 0.85 => "Domina", >= 0.65 => "Bom", >= 0.45 => "Em progresso", _ => "A iniciar" };

        // ---- avaliação dos materiais ----
        public static List<AvaliacaoMaterial> Avaliacoes
        {
            get
            {
                try { return JsonSerializer.Deserialize<List<AvaliacaoMaterial>>(Preferences.Default.Get(AvaliacoesKey, "[]")) ?? new(); }
                catch (JsonException) { return new(); }
            }
        }

        /// <summary>Avaliações do material, incluindo as dos colegas (simuladas de forma fixa, sem servidor).</summary>
        public static List<AvaliacaoMaterial> AvaliacoesDoMaterial(int materialId)
        {
            var colegas = new[] { ("Beatriz Lopes", 5, "Muito claro, ajudou-me no teste."), ("Diogo Alves", 4, "Bom, mas podia ter mais exemplos."), ("Inês Carvalho", 4, "Útil para rever."), ("Hugo Teixeira", 3, "Algumas partes confusas.") };
            var simuladas = colegas.Where((c, i) => (materialId + i) % 3 != 0)
                .Select((c, i) => new AvaliacaoMaterial(materialId, c.Item1, Math.Clamp(c.Item2 - (materialId + i) % 2, 2, 5), c.Item3, DateTime.Today.AddDays(-(materialId * 3 + i) % 20)));
            return Avaliacoes.Where(a => a.MaterialId == materialId).Concat(simuladas).OrderByDescending(a => a.Quando).ToList();
        }

        public static List<AvaliacaoMaterial> AvaliacoesDe(string aluno) => Avaliacoes.Where(a => a.Aluno == aluno).ToList();

        public static AvaliacaoMaterial? MinhaAvaliacao(int materialId) =>
            Avaliacoes.FirstOrDefault(a => a.MaterialId == materialId && a.Aluno == AuthService.Aluno.Nome);

        public static void Avaliar(int materialId, int estrelas, string comentario)
        {
            var lista = Avaliacoes.Where(a => !(a.MaterialId == materialId && a.Aluno == AuthService.Aluno.Nome)).ToList();
            lista.Add(new AvaliacaoMaterial(materialId, AuthService.Aluno.Nome, estrelas, comentario, DateTime.Now));
            Preferences.Default.Set(AvaliacoesKey, JsonSerializer.Serialize(lista));
            LogService.Info("Materiais", $"Material {materialId} avaliado com {estrelas} estrelas");
        }
    }
}
