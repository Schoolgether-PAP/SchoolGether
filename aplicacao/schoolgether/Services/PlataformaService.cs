using System.Text.Json;
using schoolgether.Models;

namespace schoolgether.Services
{
    public record Plano(string Nome, int Contas, decimal PrecoMensal, string[] Inclui);

    public record Fatura(string Numero, DateTime Data, string Descricao, decimal Valor, decimal Desconto, bool Paga)
    {
        public decimal Total => Math.Max(0, Valor - Desconto);
    }

    public record Promocao(string Codigo, string Titulo, int Percentagem, string Alvo, DateTime Validade, string Descricao)
    {
        public bool Geral => Alvo == PlataformaService.TodosClientes;
        public bool Valida => DateTime.Today <= Validade;
    }

    public record Sancao(int Id, string Pessoa, string Papel, string Tipo, string Motivo, DateTime Inicio, DateTime? Fim, string AplicadaPor, bool Levantada)
    {
        public bool Ativa => !Levantada && (Fim is null || Fim > DateTime.Now);
    }

    public record AvaliacaoPlataforma(string Cliente, int Estrelas, string Comentario, DateTime Quando);

    public record Cliente(string Nome, string Cidade, string Plano, int ContasUsadas, DateTime Desde, bool Real);

    public record MaterialPartilhado(int Id, string Instituicao, string Disciplina, string Titulo, string Descricao, string Autor, int Importacoes);

    // Parte "comercial" e de suporte da plataforma. Tudo é FICTÍCIO (sem pagamentos reais): serve para demonstrar
    // planos, faturas, promoções, sanções, opiniões dos clientes e o acesso assistido do suporte.
    public static class PlataformaService
    {
        public const string TodosClientes = "Todos os clientes";

        private const string PlanoKey = "plano_atual";
        private const string FaturasKey = "faturas_extra";
        private const string PromosKey = "promocoes";
        private const string PromoAplicadaKey = "promocao_aplicada";
        private const string SancoesKey = "sancoes";
        private const string AvaliacoesKey = "avaliacoes_plataforma";
        private const string AcessoKey = "acesso_suporte_ate";
        private const string AcessosHistKey = "acessos_suporte";
        private const string ModoSuporteKey = "modo_suporte";
        private const string PartilhadosKey = "materiais_partilhados_rede";
        private const string ImportadosKey = "materiais_importados_rede";

        private static T Ler<T>(string chave, T vazio)
        {
            try { return JsonSerializer.Deserialize<T>(Preferences.Default.Get(chave, string.Empty)) ?? vazio; }
            catch (JsonException) { return vazio; }
        }

        private static void Gravar<T>(string chave, T valor) => Preferences.Default.Set(chave, JsonSerializer.Serialize(valor));

        // ---- planos ----
        public static readonly Plano[] Planos =
        {
            new("Essencial", 100, 49m, new[] { "Até 100 contas", "Materiais e trabalhos", "Calendário e avisos" }),
            new("Profissional", 300, 119m, new[] { "Até 300 contas", "Tudo do Essencial", "Estatísticas da turma", "Partilha entre escolas" }),
            new("Premium", 1000, 249m, new[] { "Até 1000 contas", "Tudo do Profissional", "Suporte prioritário", "Relatórios avançados" })
        };

        public static Plano PlanoAtual => Planos.FirstOrDefault(p => p.Nome == Preferences.Default.Get(PlanoKey, "Essencial")) ?? Planos[0];

        public static void MudarPlano(Plano novo)
        {
            var antigo = PlanoAtual;
            Preferences.Default.Set(PlanoKey, novo.Nome);
            var promo = PromocaoAplicada;
            var desconto = promo is null ? 0 : Math.Round(novo.PrecoMensal * promo.Percentagem / 100m, 2);
            var faturas = Ler(FaturasKey, new List<Fatura>());
            faturas.Add(new Fatura($"FT 2026/{120 + faturas.Count}", DateTime.Now, $"Mudança de plano: {antigo.Nome} → {novo.Nome}" + (promo is null ? "" : $" · {promo.Codigo}"), novo.PrecoMensal, desconto, true));
            Gravar(FaturasKey, faturas);
            InstituicaoService.Registar("Turmas", $"Plano alterado de {antigo.Nome} para {novo.Nome}");
            LogService.Info("Faturação", $"Plano alterado: {antigo.Nome} → {novo.Nome}");
        }

        public static List<Fatura> Faturas
        {
            get
            {
                // histórico fictício dos últimos meses + faturas geradas por mudanças de plano
                var base_ = Enumerable.Range(1, 6).Select(i =>
                {
                    var data = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i);
                    return new Fatura($"FT 2026/{100 + 6 - i}", data, $"Plano Essencial · {data.ToString("MMMM yyyy", EscolaService.Pt)}", 49m, i == 4 ? 9.8m : 0, true);
                });
                return base_.Concat(Ler(FaturasKey, new List<Fatura>())).OrderByDescending(f => f.Data).ToList();
            }
        }

        // ---- promoções ----
        public static List<Promocao> Promocoes
        {
            get
            {
                var guardadas = Ler(PromosKey, new List<Promocao>());
                if (guardadas.Count == 0 && !Preferences.Default.ContainsKey(PromosKey))
                {
                    guardadas = new()
                    {
                        new("NATAL26", "Natal na escola", 20, TodosClientes, new DateTime(2026, 12, 31), "20% em qualquer plano até ao fim do ano."),
                        new("PRO3MESES", "Experimenta o Profissional", 30, EscolaService.Instituicao, new DateTime(2027, 1, 31), "Oferta só para a vossa escola: 30% ao passar para o Profissional.")
                    };
                    Gravar(PromosKey, guardadas);
                }
                return guardadas;
            }
        }

        public static List<Promocao> PromocoesPara(string cliente) => Promocoes.Where(p => p.Valida && (p.Geral || p.Alvo == cliente)).ToList();

        public static void CriarPromocao(Promocao p)
        {
            Gravar(PromosKey, Promocoes.Where(x => x.Codigo != p.Codigo).Append(p).ToList());
            LogService.Info("Promoções", $"Promoção {p.Codigo} criada ({p.Percentagem}%, {p.Alvo})");
        }

        public static void ApagarPromocao(string codigo)
        {
            Gravar(PromosKey, Promocoes.Where(x => x.Codigo != codigo).ToList());
            if (Preferences.Default.Get(PromoAplicadaKey, "") == codigo) Preferences.Default.Remove(PromoAplicadaKey);
        }

        public static Promocao? PromocaoAplicada => PromocoesPara(EscolaService.Instituicao).FirstOrDefault(p => p.Codigo == Preferences.Default.Get(PromoAplicadaKey, ""));

        public static void AplicarPromocao(string? codigo)
        {
            if (codigo is null) Preferences.Default.Remove(PromoAplicadaKey);
            else Preferences.Default.Set(PromoAplicadaKey, codigo);
        }

        // ---- clientes e relatório financeiro (suporte) ----
        public static List<Cliente> Clientes => new()
        {
            new(EscolaService.Instituicao, "Exemplo", PlanoAtual.Nome, InstituicaoService.ContasUsadas, new DateTime(2025, 9, 1), true),
            new("Escola Secundária do Norte", "Braga", "Profissional", 241, new DateTime(2025, 10, 6), false),
            new("Agrupamento Vale Verde", "Viseu", "Premium", 712, new DateTime(2024, 9, 12), false),
            new("Colégio Atlântico", "Porto", "Essencial", 88, new DateTime(2026, 2, 20), false),
            new("Escola Profissional do Sul", "Faro", "Profissional", 199, new DateTime(2025, 1, 15), false),
            new("Escola Básica da Serra", "Guarda", "Essencial", 57, new DateTime(2026, 9, 1), false)
        };

        public static decimal PrecoDe(string plano) => Planos.FirstOrDefault(p => p.Nome == plano)?.PrecoMensal ?? 0;

        public static decimal ReceitaMensal => Clientes.Sum(c => PrecoDe(c.Plano));

        /// <summary>Receita fictícia dos últimos 6 meses (cresce com novos clientes).</summary>
        public static List<(string Mes, decimal Valor)> ReceitaPorMes()
        {
            var lista = new List<(string, decimal)>();
            for (var i = 5; i >= 0; i--)
            {
                var mes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i);
                var valor = Clientes.Where(c => c.Desde <= mes.AddMonths(1)).Sum(c => PrecoDe(c.Plano));
                lista.Add((mes.ToString("MMM", EscolaService.Pt).TrimEnd('.'), valor));
            }
            return lista;
        }

        // ---- sanções ----
        public static List<Sancao> Sancoes => Ler(SancoesKey, new List<Sancao>()).OrderByDescending(s => s.Inicio).ToList();

        public static void AplicarSancao(string pessoa, string papel, string tipo, string motivo, int? dias, string por)
        {
            var lista = Ler(SancoesKey, new List<Sancao>());
            lista.Add(new Sancao(lista.Count + 1, pessoa, papel, tipo, motivo, DateTime.Now, dias is null ? null : DateTime.Now.AddDays(dias.Value), por, false));
            Gravar(SancoesKey, lista);
            InstituicaoService.Registar(papel == "Professor" ? "Professores" : "Alunos", $"{tipo} aplicada a {pessoa}");
            LogService.Info("Sanções", $"{tipo} aplicada a um {papel.ToLowerInvariant()}");
        }

        public static void LevantarSancao(int id)
        {
            var lista = Ler(SancoesKey, new List<Sancao>()).Select(s => s.Id == id ? s with { Levantada = true } : s).ToList();
            Gravar(SancoesKey, lista);
            LogService.Info("Sanções", $"Sanção {id} levantada");
        }

        public static Sancao? SuspensaoAtiva(string pessoa) =>
            Sancoes.FirstOrDefault(s => s.Ativa && s.Pessoa == pessoa && s.Tipo.StartsWith("Suspensão"));

        public static Sancao? SancaoAtiva(string pessoa) => Sancoes.FirstOrDefault(s => s.Ativa && s.Pessoa == pessoa);

        // ---- avaliações da plataforma ----
        public static List<AvaliacaoPlataforma> AvaliacoesPlataforma
        {
            get
            {
                var fixas = new List<AvaliacaoPlataforma>
                {
                    new("Escola Secundária do Norte", 5, "Os professores adoraram a correção automática.", new DateTime(2026, 11, 2)),
                    new("Agrupamento Vale Verde", 4, "Muito boa. Falta exportar notas para Excel.", new DateTime(2026, 10, 18)),
                    new("Colégio Atlântico", 4, "Simples de usar, os alunos aderiram bem.", new DateTime(2026, 10, 3)),
                    new("Escola Profissional do Sul", 3, "Boa ideia, mas o arranque foi lento.", new DateTime(2026, 9, 21))
                };
                return Ler(AvaliacoesKey, new List<AvaliacaoPlataforma>()).Concat(fixas).OrderByDescending(a => a.Quando).ToList();
            }
        }

        public static AvaliacaoPlataforma? MinhaAvaliacaoPlataforma => Ler(AvaliacoesKey, new List<AvaliacaoPlataforma>()).FirstOrDefault();

        public static void AvaliarPlataforma(int estrelas, string comentario)
        {
            Gravar(AvaliacoesKey, new List<AvaliacaoPlataforma> { new(EscolaService.Instituicao, estrelas, comentario, DateTime.Now) });
            LogService.Info("Opinião", $"Cliente avaliou a plataforma com {estrelas} estrelas");
        }

        // ---- acesso assistido do suporte ----
        public static DateTime? AcessoSuporteAte
        {
            get
            {
                var t = Preferences.Default.Get(AcessoKey, 0L);
                return t == 0 || new DateTime(t) < DateTime.Now ? null : new DateTime(t);
            }
        }

        public static void PermitirAcesso(int horas)
        {
            Preferences.Default.Set(AcessoKey, DateTime.Now.AddHours(horas).Ticks);
            HistoricoAcesso($"A escola autorizou o acesso do suporte durante {horas} h");
        }

        public static void RevogarAcesso()
        {
            Preferences.Default.Remove(AcessoKey);
            HistoricoAcesso("A escola retirou a autorização de acesso do suporte");
            if (EmModoSuporte) Preferences.Default.Remove(ModoSuporteKey);
        }

        public static List<string> HistoricoAcessos => Ler(AcessosHistKey, new List<string>());

        private static void HistoricoAcesso(string texto)
        {
            var lista = HistoricoAcessos;
            lista.Insert(0, $"{DateTime.Now:dd/MM HH:mm} · {texto}");
            Gravar(AcessosHistKey, lista.Take(30).ToList());
            LogService.Info("Acesso assistido", texto);
        }

        public static bool EmModoSuporte => Preferences.Default.Get(ModoSuporteKey, false);

        /// <summary>O suporte entra no painel da escola (só se a escola autorizou). A sessão de suporte fica guardada para voltar.</summary>
        public static bool EntrarComoCliente()
        {
            if (AcessoSuporteAte is null) return false;
            HistoricoAcesso("O suporte entrou no painel da escola");
            Preferences.Default.Set(ModoSuporteKey, true);
            SessionService.Set(AuthService.Instituicao);
            return true;
        }

        public static void SairDoModoSuporte()
        {
            HistoricoAcesso("O suporte saiu do painel da escola");
            Preferences.Default.Remove(ModoSuporteKey);
            SessionService.Set(AuthService.Suporte);
        }

        // ---- partilha gratuita de materiais entre instituições ----
        public static readonly MaterialPartilhado[] Rede =
        {
            new(9001, "Escola Secundária do Norte", "Programação", "Fichas de vetores em C#", "12 exercícios graduados sobre vetores, com soluções comentadas.", "Rui Matos", 34),
            new(9002, "Agrupamento Vale Verde", "Matemática", "Funções afins: resumo visual", "Resumo de duas páginas com gráficos e exemplos resolvidos.", "Carla Pinto", 57),
            new(9003, "Colégio Atlântico", "Português", "Guião de leitura: Os Maias", "Perguntas por capítulo para a leitura orientada.", "Sofia Reis", 21),
            new(9004, "Escola Profissional do Sul", "Programação", "Projeto: jogo da forca", "Enunciado, critérios de avaliação e código de partida.", "Tiago Nunes", 45),
            new(9005, "Agrupamento Vale Verde", "Inglês", "Vocabulary: technology", "Lista de vocabulário técnico com exercícios de associação.", "Mark Silva", 18)
        };

        public static HashSet<int> Importados => Ler(ImportadosKey, new HashSet<int>());

        public static void Importar(MaterialPartilhado m)
        {
            var turma = EscolaService.Turmas.FirstOrDefault(t => t.Disciplinas.Any(d => d.Nome == m.Disciplina))?.Id ?? "A";
            EscolaService.Adicionar(new MaterialEscolar
            {
                TurmaId = turma,
                Disciplina = m.Disciplina,
                Titulo = m.Titulo,
                Descricao = $"{m.Descricao}\n\nPartilhado gratuitamente por {m.Instituicao} ({m.Autor}).",
                Publicado = false,
                AnoLetivo = EscolaService.AnoLetivoAtual,
                Autor = $"{m.Autor} · {m.Instituicao}",
                CriadoEm = DateTime.Now
            });
            var set = Importados;
            set.Add(m.Id);
            Gravar(ImportadosKey, set);
            InstituicaoService.Registar("Materiais", $"Importou \"{m.Titulo}\" de {m.Instituicao}");
        }

        public static HashSet<int> PartilhadosNaRede => Ler(PartilhadosKey, new HashSet<int>());

        public static void AlternarPartilha(int materialId)
        {
            var set = PartilhadosNaRede;
            if (!set.Remove(materialId)) set.Add(materialId);
            Gravar(PartilhadosKey, set);
        }
    }
}
