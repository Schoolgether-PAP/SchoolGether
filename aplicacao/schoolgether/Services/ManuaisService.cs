namespace schoolgether.Services
{
    public record Pagina(string Titulo, string Texto, string[]? Pontos = null, string? Exemplo = null, bool Codigo = false);
    public record Desafio(string Texto, string[] Opcoes, int Certa, string Explicacao);
    public record Capitulo(string Emoji, string Titulo, Pagina[] Paginas, Desafio? Teste = null);
    public record Manual(string Titulo, string Disciplina, string Descricao, Capitulo[] Capitulos)
    {
        public IEnumerable<(Capitulo Capitulo, Pagina Pagina, int Indice)> Todas()
        {
            var i = 0;
            foreach (var c in Capitulos)
                foreach (var p in c.Paginas)
                    yield return (c, p, i++);
        }

        public int TotalPaginas => Capitulos.Sum(c => c.Paginas.Length);
    }

    /// <summary>Manual escrito por um docente na app.</summary>
    public record ManualDocente(Manual Manual, string Autor, DateTime Atualizado);

    /// <summary>Manuais do catálogo: explicação da matéria de cada disciplina, dividida em capítulos e páginas.
    /// O progresso de leitura fica guardado neste dispositivo, por conta.</summary>
    public static class ManuaisService
    {
        public static Manual? Para(string titulo) => Todos.FirstOrDefault(m => m.Titulo.Equals(titulo, StringComparison.OrdinalIgnoreCase));

        // ---------- progresso ----------

        private static string ChaveEstavel(Manual m, string o)
        {
            var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(m.Titulo + "|" + (SessionService.Current?.Email ?? "").ToLowerInvariant()));
            return $"manual_{o}_{Convert.ToHexString(bytes)[..12]}";
        }

        public static HashSet<int> Lidas(Manual m) =>
            Preferences.Default.Get(ChaveEstavel(m, "lidas"), string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet();

        public static int Ultima(Manual m) => Preferences.Default.Get(ChaveEstavel(m, "ultima"), 0);

        public static void MarcarLida(Manual m, int indice)
        {
            var lidas = Lidas(m);
            lidas.Add(indice);
            Preferences.Default.Set(ChaveEstavel(m, "lidas"), string.Join(',', lidas.OrderBy(x => x)));
            Preferences.Default.Set(ChaveEstavel(m, "ultima"), indice);
        }

        public static double Progresso(Manual m) => m.TotalPaginas == 0 ? 0 : (double)Lidas(m).Count / m.TotalPaginas;

        public static bool DesafioFeito(Manual m, int capitulo) => Preferences.Default.Get(ChaveEstavel(m, $"desafio{capitulo}"), false);

        public static void MarcarDesafio(Manual m, int capitulo) => Preferences.Default.Set(ChaveEstavel(m, $"desafio{capitulo}"), true);

        // ---------- manuais criados pelos docentes ----------

        private const string CriadosKey = "manuais_docente";
        private static List<ManualDocente>? _criados;

        /// <summary>Todos os manuais: os da app e os criados pelos docentes neste dispositivo.</summary>
        public static Manual[] Todos => _base.Concat(Criados.Select(c => c.Manual)).ToArray();

        public static IReadOnlyList<ManualDocente> Criados => _criados ??= LerCriados();

        public static bool EDoDocente(Manual m) => Criados.Any(c => c.Manual.Titulo.Equals(m.Titulo, StringComparison.OrdinalIgnoreCase));

        public static bool TituloLivre(string titulo, string? tituloAtual) =>
            !Todos.Any(m => m.Titulo.Equals(titulo, StringComparison.OrdinalIgnoreCase) && !m.Titulo.Equals(tituloAtual ?? "", StringComparison.OrdinalIgnoreCase));

        /// <summary>Cria ou substitui (pelo título antigo) um manual do docente.</summary>
        public static void GuardarCriado(Manual manual, string autor, string? tituloAntigo = null)
        {
            var lista = LerCriados();
            lista.RemoveAll(c => c.Manual.Titulo.Equals(tituloAntigo ?? manual.Titulo, StringComparison.OrdinalIgnoreCase));
            lista.Add(new ManualDocente(manual, autor, DateTime.Now));
            GravarCriados(lista);
            InstituicaoService.Registar("Materiais", $"{autor} {(tituloAntigo is null ? "criou" : "editou")} o manual \"{manual.Titulo}\"");
        }

        public static void ApagarCriado(string titulo)
        {
            var lista = LerCriados();
            lista.RemoveAll(c => c.Manual.Titulo.Equals(titulo, StringComparison.OrdinalIgnoreCase));
            GravarCriados(lista);
        }

        private static List<ManualDocente> LerCriados()
        {
            try { return System.Text.Json.JsonSerializer.Deserialize<List<ManualDocente>>(Preferences.Default.Get(CriadosKey, string.Empty)) ?? new(); }
            catch (System.Text.Json.JsonException) { return new(); }
        }

        private static void GravarCriados(List<ManualDocente> lista)
        {
            Preferences.Default.Set(CriadosKey, System.Text.Json.JsonSerializer.Serialize(lista));
            _criados = lista;
        }

        // ---------- conteúdo ----------

        private static readonly Manual[] _base =
        {
            new("Introdução à Programação em C#", "Programação",
                "Os primeiros passos para escrever programas: variáveis, decisões, repetições e métodos.",
                new[]
                {
                    new Capitulo("🧱", "Variáveis e tipos de dados", new[]
                    {
                        new Pagina("O que é um programa?",
                            "Um programa é uma lista de instruções que o computador executa por ordem, de cima para baixo. Em C#, cada instrução termina com ponto e vírgula (;). O computador não adivinha nada: faz exatamente o que lhe dizemos, por isso a ordem e a precisão das instruções são muito importantes.",
                            new[] { "As instruções são executadas por ordem", "Cada instrução termina com ;", "Console.WriteLine mostra texto no ecrã" },
                            "Console.WriteLine(\"Olá, mundo!\");\nConsole.WriteLine(\"Bem-vindo à SchoolGether\");", true),
                        new Pagina("Variáveis",
                            "Uma variável é uma «caixa» com nome onde guardamos um valor para o usar mais tarde. Ao criá-la indicamos o tipo (que valores aceita), o nome e, normalmente, o valor inicial. O valor pode mudar ao longo do programa, mas o tipo não.",
                            new[] { "int → números inteiros (12, -3)", "double → números decimais (9.5)", "string → texto (\"Ana\")", "bool → verdadeiro ou falso" },
                            "int idade = 17;\ndouble media = 14.5;\nstring nome = \"Ana\";\nbool aprovado = true;\n\nidade = idade + 1; // agora vale 18", true),
                        new Pagina("Operadores",
                            "Com operadores fazemos contas e comparações. Os aritméticos calculam valores; os de comparação devolvem sempre um bool. Atenção: a divisão entre dois int descarta a parte decimal (7 / 2 dá 3). Para obter 3,5 pelo menos um dos valores tem de ser double.",
                            new[] { "+  -  *  /  % (resto da divisão)", "==  !=  >  <  >=  <= (comparação)", "&& (e)  || (ou)  ! (não)" },
                            "int a = 7, b = 2;\nConsole.WriteLine(a / b);   // 3\nConsole.WriteLine(a % b);   // 1\nConsole.WriteLine(7.0 / 2); // 3.5\nbool maior = a > b;         // true", true),
                    }, new Desafio("Qual é o tipo certo para guardar a média 14,5?", new[] { "int", "double", "bool", "string" }, 1,
                        "Valores com casas decimais guardam-se em double. Um int só aceita números inteiros.")),
                    new Capitulo("🔀", "Decisões e repetições", new[]
                    {
                        new Pagina("if e else",
                            "O if permite ao programa tomar decisões: o bloco só é executado se a condição for verdadeira. O else trata o caso contrário, e o else if permite testar várias condições seguidas.",
                            new[] { "A condição vai entre parênteses", "O bloco vai entre chavetas { }", "Só um dos ramos é executado" },
                            "if (nota >= 10)\n{\n    Console.WriteLine(\"Aprovado\");\n}\nelse if (nota >= 8)\n{\n    Console.WriteLine(\"Pode fazer recuperação\");\n}\nelse\n{\n    Console.WriteLine(\"Reprovado\");\n}", true),
                        new Pagina("Ciclos for e while",
                            "Os ciclos repetem instruções. Usamos o for quando sabemos quantas vezes queremos repetir e o while quando repetimos enquanto uma condição for verdadeira. Cuidado com os ciclos infinitos: a condição tem de acabar por ficar falsa.",
                            new[] { "for → número conhecido de repetições", "while → repete enquanto a condição for verdadeira", "break sai do ciclo imediatamente" },
                            "for (int i = 1; i <= 5; i++)\n{\n    Console.WriteLine($\"Volta {i}\");\n}\n\nint vidas = 3;\nwhile (vidas > 0)\n{\n    vidas--;\n}", true),
                    }, new Desafio("Quantas vezes é mostrada a mensagem em for (int i = 0; i < 4; i++)?", new[] { "3", "4", "5", "Infinitas" }, 1,
                        "O i toma os valores 0, 1, 2 e 3. Quando chega a 4, a condição i < 4 é falsa e o ciclo termina.")),
                    new Capitulo("🧩", "Métodos", new[]
                    {
                        new Pagina("Criar um método",
                            "Um método é um bloco de código com nome que podemos chamar sempre que precisarmos. Evita repetir código e torna o programa mais fácil de ler. Pode receber valores (parâmetros) e devolver um resultado com return.",
                            new[] { "void → o método não devolve nada", "Os parâmetros vão entre parênteses", "return devolve o resultado" },
                            "static double Media(double a, double b)\n{\n    return (a + b) / 2;\n}\n\ndouble m = Media(12, 17); // 14.5", true),
                        new Pagina("Boas práticas",
                            "Um bom método faz uma só coisa e tem um nome que diz o que faz (CalcularMedia, MostrarMenu). Nomes claros, código bem indentado e comentários só onde a intenção não é óbvia tornam o programa fácil de manter — por ti e pelos teus colegas.",
                            new[] { "Um método, uma tarefa", "Nomes que explicam a intenção", "Testa cada método com vários valores" }),
                    }, new Desafio("O que faz a palavra return?", new[] { "Termina o programa", "Repete o método", "Devolve um valor a quem chamou o método", "Mostra texto no ecrã" }, 2,
                        "return termina o método e entrega o valor a quem o chamou, por exemplo para guardar numa variável.")),
                }),

            new("Bases de Dados Relacionais", "Bases de Dados",
                "Como organizar informação em tabelas e consultá-la com SQL.",
                new[]
                {
                    new Capitulo("🗂️", "Tabelas e chaves", new[]
                    {
                        new Pagina("O que é uma base de dados?",
                            "Uma base de dados é um conjunto organizado de informação guardada de forma permanente. Nas bases de dados relacionais, a informação fica em tabelas: cada linha é um registo (por exemplo, um aluno) e cada coluna é um atributo (nome, data de nascimento, turma).",
                            new[] { "Tabela → conjunto de registos do mesmo tipo", "Linha (registo) → um elemento", "Coluna (campo) → uma característica" }),
                        new Pagina("Chave primária e chave estrangeira",
                            "A chave primária identifica cada registo de forma única — nunca se repete nem fica vazia (ex.: IdAluno). A chave estrangeira é uma coluna que aponta para a chave primária de outra tabela e cria a relação entre as duas (ex.: IdTurma na tabela Alunos).",
                            new[] { "PK → única e obrigatória", "FK → liga tabelas", "Relações 1:N são as mais comuns" },
                            "Turmas(IdTurma PK, Nome)\nAlunos(IdAluno PK, Nome, IdTurma FK → Turmas)", true),
                    }, new Desafio("Para que serve uma chave estrangeira?", new[] { "Encriptar os dados", "Ligar uma tabela a outra", "Ordenar os registos", "Apagar registos repetidos" }, 1,
                        "A chave estrangeira guarda o valor da chave primária de outra tabela, criando a relação entre as duas.")),
                    new Capitulo("🔎", "Consultas SQL", new[]
                    {
                        new Pagina("SELECT, WHERE e ORDER BY",
                            "O SQL é a linguagem usada para falar com a base de dados. O SELECT escolhe as colunas, o FROM indica a tabela, o WHERE filtra as linhas e o ORDER BY ordena o resultado.",
                            new[] { "SELECT colunas FROM tabela", "WHERE filtra linhas", "ORDER BY ... ASC/DESC ordena" },
                            "SELECT Nome, Media\nFROM Alunos\nWHERE Media >= 10\nORDER BY Media DESC;", true),
                        new Pagina("Juntar tabelas com JOIN",
                            "Quando a informação está em várias tabelas, usamos o JOIN para as juntar através das chaves. O INNER JOIN devolve apenas as linhas que têm correspondência nas duas tabelas.",
                            new[] { "JOIN ... ON indica a ligação", "INNER JOIN → só correspondências", "LEFT JOIN → todas as linhas da tabela da esquerda" },
                            "SELECT a.Nome, t.Nome AS Turma\nFROM Alunos a\nINNER JOIN Turmas t ON t.IdTurma = a.IdTurma;", true),
                        new Pagina("Contar e agrupar",
                            "As funções de agregação resumem muitos valores num só: COUNT conta, AVG faz a média, SUM soma, MAX e MIN encontram extremos. Com GROUP BY calculamos um resultado por grupo, por exemplo o número de alunos por turma.",
                            null,
                            "SELECT IdTurma, COUNT(*) AS Alunos, AVG(Media) AS MediaTurma\nFROM Alunos\nGROUP BY IdTurma;", true),
                    }, new Desafio("Que cláusula filtra as linhas de uma consulta?", new[] { "ORDER BY", "GROUP BY", "WHERE", "FROM" }, 2,
                        "O WHERE mantém só as linhas que cumprem a condição. O ORDER BY ordena e o GROUP BY agrupa.")),
                }),

            new("Redes de Computadores", "Redes",
                "Como os computadores comunicam: endereços, equipamentos e a Internet.",
                new[]
                {
                    new Capitulo("🌐", "Conceitos base", new[]
                    {
                        new Pagina("O que é uma rede?",
                            "Uma rede é um conjunto de dispositivos ligados que partilham informação e recursos, como impressoras ou acesso à Internet. Classificam-se pelo alcance: PAN (pessoal, ex.: Bluetooth), LAN (uma sala ou escola), MAN (uma cidade) e WAN (países inteiros — a Internet é a maior WAN).",
                            new[] { "LAN → rede local", "WAN → rede alargada", "A Internet é uma rede de redes" }),
                        new Pagina("Equipamentos",
                            "O switch liga os dispositivos dentro da mesma rede local e envia cada mensagem só para o destino certo. O router liga redes diferentes entre si — por exemplo, a rede da escola à Internet. O access point permite ligar dispositivos sem fios (Wi-Fi).",
                            new[] { "Switch → dentro da LAN", "Router → entre redes", "Access point → Wi-Fi" }),
                    }, new Desafio("Que equipamento liga a rede da escola à Internet?", new[] { "Switch", "Router", "Teclado", "Monitor" }, 1,
                        "O router encaminha os pacotes entre redes diferentes, como a LAN da escola e a Internet.")),
                    new Capitulo("📮", "Endereços e protocolos", new[]
                    {
                        new Pagina("Endereço IP",
                            "Cada dispositivo numa rede tem um endereço IP, como a morada de uma casa. No IPv4 tem quatro números entre 0 e 255 (ex.: 192.168.1.20). A máscara de sub-rede indica que parte do endereço identifica a rede e que parte identifica o dispositivo.",
                            new[] { "IPv4 → 4 números de 0 a 255", "192.168.x.x → endereços privados", "O DHCP atribui IPs automaticamente" },
                            "IP:      192.168.1.20\nMáscara: 255.255.255.0\nRede:    192.168.1.0", true),
                        new Pagina("Protocolos do dia a dia",
                            "Um protocolo é um conjunto de regras de comunicação. O HTTP/HTTPS serve para páginas web (o S significa ligação cifrada), o DNS traduz nomes como escola.pt em endereços IP e o TCP garante que os dados chegam completos e pela ordem certa.",
                            new[] { "HTTPS → web segura", "DNS → nomes para IPs", "TCP → entrega fiável" }),
                    }, new Desafio("O que faz o DNS?", new[] { "Cifra as palavras-passe", "Traduz nomes de sites em endereços IP", "Liga o Wi-Fi", "Acelera o computador" }, 1,
                        "O DNS funciona como uma lista telefónica: recebe um nome (escola.pt) e devolve o endereço IP correspondente.")),
                }),

            new("Matemática Discreta", "Matemática",
                "Lógica, conjuntos e contagem — a matemática por trás da informática.",
                new[]
                {
                    new Capitulo("🔣", "Lógica proposicional", new[]
                    {
                        new Pagina("Proposições",
                            "Uma proposição é uma frase que é verdadeira (V) ou falsa (F), nunca as duas. «Lisboa é a capital de Portugal» é uma proposição verdadeira. Com os conectivos e (∧), ou (∨) e não (¬) construímos proposições compostas.",
                            new[] { "p ∧ q só é V se ambas forem V", "p ∨ q é V se pelo menos uma for V", "¬p troca o valor lógico" }),
                        new Pagina("Tabelas de verdade",
                            "Uma tabela de verdade mostra o valor de uma expressão para todas as combinações possíveis. Com n proposições existem 2ⁿ linhas. É a mesma lógica usada nas condições if de um programa.",
                            null,
                            "p | q | p ∧ q | p ∨ q\nV | V |   V   |   V\nV | F |   F   |   V\nF | V |   F   |   V\nF | F |   F   |   F", true),
                    }, new Desafio("Se p é verdadeira e q é falsa, quanto vale p ∧ q?", new[] { "Verdadeira", "Falsa", "Depende", "Não se pode saber" }, 1,
                        "A conjunção (e) só é verdadeira quando as duas proposições são verdadeiras.")),
                    new Capitulo("🎲", "Conjuntos e contagem", new[]
                    {
                        new Pagina("Conjuntos",
                            "Um conjunto é uma coleção de elementos sem repetições. A união (A ∪ B) junta os elementos dos dois conjuntos; a interseção (A ∩ B) fica só com os comuns; a diferença (A \\ B) fica com os que estão em A mas não em B.",
                            null,
                            "A = {1, 2, 3}   B = {3, 4}\nA ∪ B = {1, 2, 3, 4}\nA ∩ B = {3}\nA \\ B = {1, 2}", true),
                        new Pagina("Princípio da multiplicação",
                            "Se uma escolha pode ser feita de m maneiras e outra de n maneiras, as duas juntas podem ser feitas de m × n maneiras. Por exemplo, com 3 camisolas e 2 calças há 3 × 2 = 6 conjuntos diferentes. Um código de 4 algarismos tem 10⁴ = 10 000 hipóteses.",
                            new[] { "Escolhas seguidas → multiplica-se", "Arranjos: a ordem importa", "Combinações: a ordem não importa" }),
                    }, new Desafio("Quantos códigos diferentes existem com 3 algarismos (0–9)?", new[] { "30", "100", "1000", "999" }, 2,
                        "Cada posição tem 10 hipóteses: 10 × 10 × 10 = 1000 códigos (de 000 a 999).")),
                }),

            new("Empreendedorismo e Gestão", "Gestão",
                "Da ideia ao negócio: planear, organizar e controlar uma empresa.",
                new[]
                {
                    new Capitulo("💡", "Da ideia ao negócio", new[]
                    {
                        new Pagina("Empreender",
                            "Empreender é transformar uma ideia numa solução com valor para alguém. Um bom negócio resolve um problema real de um público concreto. Antes de investir, é preciso validar a ideia: falar com potenciais clientes, estudar a concorrência e perceber quanto estariam dispostos a pagar.",
                            new[] { "Começa pelo problema, não pelo produto", "Conhece o teu cliente", "Valida antes de investir" }),
                        new Pagina("Análise SWOT",
                            "A análise SWOT ajuda a avaliar um projeto. Forças e Fraquezas são internas (dependem de nós); Oportunidades e Ameaças são externas (vêm do mercado). Serve para aproveitar as forças, corrigir as fraquezas e preparar respostas às ameaças.",
                            new[] { "S – Forças (internas)", "W – Fraquezas (internas)", "O – Oportunidades (externas)", "T – Ameaças (externas)" }),
                    }, new Desafio("Na análise SWOT, um novo concorrente no mercado é…", new[] { "Uma força", "Uma fraqueza", "Uma oportunidade", "Uma ameaça" }, 3,
                        "Um concorrente é um fator externo que pode prejudicar o negócio — logo, uma ameaça.")),
                    new Capitulo("📊", "Gerir uma empresa", new[]
                    {
                        new Pagina("As funções da gestão",
                            "Gerir é planear (definir objetivos e como os atingir), organizar (distribuir tarefas e recursos), dirigir (motivar e coordenar as pessoas) e controlar (comparar os resultados com o planeado e corrigir o que for preciso).",
                            new[] { "Planear", "Organizar", "Dirigir", "Controlar" }),
                        new Pagina("Receitas, custos e lucro",
                            "As receitas são o dinheiro que entra com as vendas; os custos são o que se gasta para produzir e funcionar. Lucro = Receitas − Custos. Os custos fixos não mudam com a quantidade vendida (renda), os variáveis sim (matérias-primas).",
                            null,
                            "Receitas: 5 000 €\nCustos fixos: 1 500 €\nCustos variáveis: 2 000 €\nLucro = 5 000 − 3 500 = 1 500 €"),
                    }, new Desafio("A renda mensal do escritório é um custo…", new[] { "Variável", "Fixo", "Extraordinário", "Nenhum destes" }, 1,
                        "A renda paga-se igual todos os meses, venda-se muito ou pouco — é um custo fixo.")),
                }),

            new("Acessibilidade Digital", "Interfaces",
                "Criar aplicações e sites que todas as pessoas conseguem usar.",
                new[]
                {
                    new Capitulo("♿", "Porquê acessibilidade?", new[]
                    {
                        new Pagina("Para todas as pessoas",
                            "Acessibilidade digital significa que qualquer pessoa — incluindo quem tem deficiência visual, auditiva, motora ou cognitiva — consegue perceber, navegar e usar uma aplicação. Beneficia toda a gente: legendas ajudam num sítio barulhento e bom contraste ajuda ao sol.",
                            new[] { "Percetível", "Operável", "Compreensível", "Robusto" }),
                        new Pagina("Leitores de ecrã",
                            "Pessoas cegas usam leitores de ecrã (TalkBack no Android, Narrador no Windows), que leem em voz alta o que está no ecrã. Por isso imagens precisam de texto alternativo, botões precisam de nomes claros e os títulos devem estar marcados como títulos.",
                            new[] { "Texto alternativo nas imagens", "Botões com nomes claros", "Ordem lógica de leitura" }),
                    }, new Desafio("Para que serve o texto alternativo de uma imagem?", new[] { "Deixar a imagem mais leve", "Ser lido por leitores de ecrã", "Mudar a cor da imagem", "Proteger direitos de autor" }, 1,
                        "O texto alternativo descreve a imagem a quem não a consegue ver, através do leitor de ecrã.")),
                    new Capitulo("🎨", "Boas práticas", new[]
                    {
                        new Pagina("Contraste e cor",
                            "O texto deve ter contraste suficiente com o fundo (pelo menos 4,5:1 para texto normal). Nunca uses só a cor para transmitir informação: um erro deve ter também um ícone ou uma mensagem, porque há pessoas que não distinguem vermelho de verde.",
                            new[] { "Contraste mínimo 4,5:1", "Cor nunca sozinha", "Texto que se pode aumentar" }),
                        new Pagina("Toque e teclado",
                            "As zonas de toque devem ter pelo menos 44 × 44 pontos para serem fáceis de acertar. Tudo o que se faz com o rato ou com o dedo deve poder ser feito com o teclado, e o foco deve ser sempre visível.",
                            new[] { "Alvos de toque ≥ 44 pt", "Tudo acessível por teclado", "Foco visível" }),
                    }, new Desafio("Qual destas práticas NÃO é acessível?", new[] { "Botões grandes", "Mostrar um erro só a vermelho", "Legendas nos vídeos", "Bom contraste" }, 1,
                        "Quem não distingue cores pode não perceber o erro. Junta sempre um texto ou ícone.")),
                }),

            new("Português — Comunicação e Texto", "Português",
                "Ler, interpretar e escrever com clareza: tipos de texto, gramática e argumentação.",
                new[]
                {
                    new Capitulo("📝", "Tipos de texto", new[]
                    {
                        new Pagina("Narrativo, descritivo e argumentativo",
                            "O texto narrativo conta uma história, com personagens, ação, tempo e espaço. O descritivo apresenta as características de alguém ou de algo. O argumentativo defende uma opinião (tese) com argumentos e exemplos, para convencer o leitor.",
                            new[] { "Narrativo → contar", "Descritivo → caracterizar", "Argumentativo → convencer" }),
                        new Pagina("Estrutura de um texto argumentativo",
                            "Na introdução apresenta-se o tema e a tese. No desenvolvimento, cada parágrafo trata um argumento, sustentado por um exemplo ou dado. Na conclusão retoma-se a tese de forma reforçada. Conectores como «além disso», «no entanto» e «em suma» dão coesão ao texto.",
                            new[] { "Introdução → tese", "Desenvolvimento → argumentos + exemplos", "Conclusão → reforço da tese" }),
                    }, new Desafio("Num texto argumentativo, a tese é…", new[] { "Um exemplo", "A opinião defendida", "O título", "A última frase" }, 1,
                        "A tese é o ponto de vista que o autor defende ao longo do texto.")),
                    new Capitulo("🔤", "Gramática essencial", new[]
                    {
                        new Pagina("Funções sintáticas",
                            "O sujeito é quem pratica (ou sofre) a ação; o predicado é o que se diz do sujeito e contém o verbo. O complemento direto responde a «o quê?» ou «quem?» sem preposição; o complemento indireto responde a «a quem?».",
                            null,
                            "«A professora (sujeito) entregou (verbo) os testes (CD) aos alunos (CI).»"),
                        new Pagina("Erros frequentes",
                            "«Há» (verbo haver) indica existência ou tempo passado; «à» é a preposição a + artigo a. «Fizeste» e não «fizestes» para tu no pretérito perfeito. «Por que» pergunta a razão; «porque» responde.",
                            new[] { "Há dois dias / Vou à escola", "Tu fizeste, tu disseste", "Porquê? → Porque…" }),
                    }, new Desafio("Qual está correta?", new[] { "Tu fizestes o trabalho", "Tu fizeste o trabalho", "Tu fazestes o trabalho", "Tu fizes-te o trabalho" }, 1,
                        "Na 2.ª pessoa do singular do pretérito perfeito: tu fizeste, tu comeste, tu disseste.")),
                }),

            new("Matemática A — Funções", "Matemática",
                "Funções afins e quadráticas, gráficos e aplicações ao dia a dia.",
                new[]
                {
                    new Capitulo("📈", "Funções afins", new[]
                    {
                        new Pagina("A função afim",
                            "Uma função afim tem a forma f(x) = mx + b. O m é o declive (quanto sobe ou desce por cada unidade de x) e o b é a ordenada na origem (onde o gráfico corta o eixo y). O gráfico é sempre uma reta.",
                            new[] { "m > 0 → crescente", "m < 0 → decrescente", "m = 0 → constante" },
                            "f(x) = 2x + 1\nf(0) = 1   f(1) = 3   f(2) = 5"),
                        new Pagina("Um exemplo real",
                            "Um tarifário cobra 5 € fixos por mês mais 0,10 € por minuto. O custo é C(m) = 0,10m + 5. Com 60 minutos: C(60) = 0,10 × 60 + 5 = 11 €. O declive (0,10) é o preço por minuto e a ordenada na origem (5) é o valor fixo.",
                            null),
                    }, new Desafio("Em f(x) = −3x + 4, a função é…", new[] { "Crescente", "Decrescente", "Constante", "Quadrática" }, 1,
                        "O declive é −3, negativo, por isso a função é decrescente.")),
                    new Capitulo("⛰️", "Funções quadráticas", new[]
                    {
                        new Pagina("A parábola",
                            "Uma função quadrática tem a forma f(x) = ax² + bx + c e o gráfico é uma parábola. Se a > 0 a concavidade é voltada para cima (tem mínimo); se a < 0 é voltada para baixo (tem máximo). O vértice é o ponto de mínimo ou máximo.",
                            new[] { "a > 0 → ∪ (mínimo)", "a < 0 → ∩ (máximo)", "Vértice: x = −b / (2a)" }),
                        new Pagina("Zeros da função",
                            "Os zeros são os valores de x onde f(x) = 0 — onde a parábola corta o eixo x. Calculam-se com a fórmula resolvente. O binómio discriminante Δ = b² − 4ac diz quantos zeros há: Δ > 0 → dois, Δ = 0 → um, Δ < 0 → nenhum.",
                            null,
                            "x = (−b ± √Δ) / (2a)\n\nx² − 5x + 6 = 0\nΔ = 25 − 24 = 1\nx = (5 ± 1) / 2 → x = 3 ou x = 2"),
                    }, new Desafio("Se Δ < 0, quantos zeros tem a função?", new[] { "Nenhum", "Um", "Dois", "Infinitos" }, 0,
                        "Não existe raiz quadrada real de um número negativo, por isso a parábola não corta o eixo x.")),
                }),

            new("English — Communication Skills", "Inglês",
                "Tempos verbais essenciais e vocabulário para escrever e falar com confiança.",
                new[]
                {
                    new Capitulo("⏱️", "Verb tenses", new[]
                    {
                        new Pagina("Present simple vs. present continuous",
                            "O present simple fala de hábitos e verdades gerais (I study every day). O present continuous fala do que está a acontecer agora ou de planos próximos (I am studying now). Na 3.ª pessoa do singular do present simple junta-se -s: she studies.",
                            new[] { "Hábitos → present simple", "Agora → present continuous", "He/she/it → +s" },
                            "I usually walk to school.\nToday I am taking the bus."),
                        new Pagina("Past simple",
                            "O past simple fala de ações terminadas no passado. Nos verbos regulares junta-se -ed (worked, played); os irregulares têm formas próprias (go → went, see → saw). Nas perguntas e negativas usa-se did + verbo na forma base.",
                            null,
                            "I finished my project yesterday.\nWe went to Lisbon last week.\nDid you see the email? — No, I didn't."),
                    }, new Desafio("Escolhe a frase correta:", new[] { "She go to school by bus.", "She goes to school by bus.", "She going to school by bus.", "She goed to school by bus." }, 1,
                        "No present simple, com he/she/it o verbo leva -s/-es: she goes.")),
                    new Capitulo("💬", "Useful language", new[]
                    {
                        new Pagina("Writing an email",
                            "Um email formal começa com «Dear Mr/Ms + apelido» e termina com «Kind regards». Num email informal podes usar «Hi» e «Best wishes». Vai direto ao assunto no primeiro parágrafo e usa parágrafos curtos.",
                            new[] { "Formal: Dear… / Kind regards", "Informal: Hi… / Best wishes", "I am writing to… (motivo)" }),
                        new Pagina("Linking words",
                            "Os conectores ligam ideias: and (adição), but (contraste), because (causa), so (consequência), however (contudo), firstly / finally (ordem). Usá-los torna o texto mais claro e é valorizado nos testes de escrita.",
                            null,
                            "I wanted to go out, but it was raining, so I stayed home.\nFirstly, … Finally, …"),
                    }, new Desafio("Que conector indica contraste?", new[] { "because", "so", "however", "and" }, 2,
                        "However (contudo, no entanto) introduz uma ideia contrária à anterior.")),
                }),

            new("Guia da PAP — Projeto", "Projeto",
                "Como planear, desenvolver e apresentar a Prova de Aptidão Profissional.",
                new[]
                {
                    new Capitulo("🗺️", "Planear o projeto", new[]
                    {
                        new Pagina("Escolher o tema",
                            "Um bom tema resolve um problema real, está ligado ao teu curso e é possível de fazer no tempo disponível. Escreve numa frase o problema, quem é afetado e como o teu projeto ajuda. Valida a ideia com o orientador antes de começar.",
                            new[] { "Problema real", "Ligado ao curso", "Exequível no prazo" }),
                        new Pagina("Objetivos e cronograma",
                            "Define objetivos SMART: específicos, mensuráveis, atingíveis, relevantes e com prazo. Divide o trabalho em fases (pesquisa, análise, desenvolvimento, testes, relatório) e coloca-as num cronograma com margem para imprevistos.",
                            new[] { "Objetivos SMART", "Fases com datas", "Margem para imprevistos" }),
                    }, new Desafio("Qual destes é um objetivo SMART?", new[] { "Fazer uma app boa", "Ter a app de login a funcionar até 15 de março", "Trabalhar muito", "Aprender programação" }, 1,
                        "É específico (login), mensurável (funciona ou não) e tem prazo (15 de março).")),
                    new Capitulo("🎤", "Relatório e apresentação", new[]
                    {
                        new Pagina("O relatório",
                            "O relatório descreve o problema, os objetivos, as tecnologias escolhidas e porquê, o desenvolvimento, os testes e as conclusões. Inclui capturas de ecrã, cita as fontes e regista as dificuldades e como as resolveste — isso mostra maturidade.",
                            new[] { "Introdução e objetivos", "Desenvolvimento e testes", "Conclusão e trabalho futuro", "Bibliografia" }),
                        new Pagina("A defesa",
                            "Prepara uma apresentação curta e visual: problema, solução, demonstração ao vivo e conclusões. Ensaia com tempo marcado, tem um plano B para a demonstração (vídeo ou capturas) e prepara respostas para as perguntas prováveis do júri.",
                            new[] { "Menos texto, mais imagens", "Demonstração ensaiada", "Plano B preparado" }),
                    }, new Desafio("Porque é importante ter um plano B na demonstração?", new[] { "Para ocupar tempo", "Porque a Internet ou o equipamento podem falhar", "Porque o júri pede", "Não é importante" }, 1,
                        "Se algo falhar no momento, um vídeo ou capturas permitem mostrar o trabalho na mesma.")),
                }),
        };
    }
}
