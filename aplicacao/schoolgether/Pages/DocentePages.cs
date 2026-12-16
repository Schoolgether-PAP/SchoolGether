using Microsoft.Maui.Controls.Shapes;
using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Peças partilhadas pelas páginas do docente.</summary>
    internal static class Docente
    {
        public static Color CorNota(double? media) => media switch
        {
            null => Ui.Cor("Gray300", "Gray500"),
            < 9.5 => Color.FromArgb("#C0392B"),
            < 14 => Color.FromArgb("#E0A100"),
            _ => Color.FromArgb("#63903B")
        };

        public static string Nota(double? media) => media is { } m ? EscolaService.Formatar(m) : "–";

        /// <summary>Cartão que se pode tocar (com animação).</summary>
        public static Border Tocavel(View conteudo, Func<Task> acao)
        {
            var cartao = Ui.Cartao(conteudo);
            cartao.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => { await Animacoes.ToqueAsync(cartao); await acao(); })
            });
            return cartao;
        }

        /// <summary>Linha de um aluno: nome, detalhe e nota colorida; abre a ficha ao tocar.</summary>
        public static View LinhaAluno(AlunoResumo a, bool abrirFicha = true)
        {
            var detalhe = $"{a.Entregues}/{a.Total} entregues" + (a.EmFalta > 0 ? $" · {a.EmFalta} em falta" : "");
            var nome = new VerticalStackLayout
            {
                Spacing = 0, VerticalOptions = LayoutOptions.Center,
                Children = { Ui.Texto((a.EmRisco ? "⚠️ " : "") + a.Nome), Ui.Discreto(detalhe) }
            };
            var linha = Ui.Linha(nome, Ui.Chip(Nota(a.Media), CorNota(a.Media).WithAlpha(0.3f)));
            linha.Padding = new Thickness(0, 9);
            var caixa = new ContentView { Content = linha };
            if (abrirFicha) caixa.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await Shell.Current.GoToAsync($"AlunoDocente?turma={a.TurmaId}&nome={Uri.EscapeDataString(a.Nome)}"))
            });
            SemanticProperties.SetDescription(caixa, $"{a.Nome}, média {Nota(a.Media)}, {detalhe}. Toca para abrir a ficha.");
            return caixa;
        }

        public static Grid DuasColunas(View a, View b)
        {
            var g = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            g.Add(a, 0);
            g.Add(b, 1);
            return g;
        }

        public static Border Degrade(View conteudo) => new()
        {
            Padding = new Thickness(22, 20),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb("#503465"), 0),
                new GradientStop(Color.FromArgb("#9475B5"), 1)
            }, new Point(0, 0), new Point(1, 1)),
            Content = conteudo
        };

        public static Label Branco(string texto, double tamanho = 15, bool negrito = false) => new()
        {
            Text = texto, FontSize = tamanho, TextColor = negrito ? Colors.White : Color.FromArgb("#F1E9F8"),
            FontAttributes = negrito ? FontAttributes.Bold : FontAttributes.None, FontFamily = negrito ? "OpenSansSemibold" : "OpenSansRegular"
        };
    }

    /// <summary>Docente: uma turma por dentro — números, alunos em risco, temas difíceis, trabalhos e todos os alunos.</summary>
    [QueryProperty(nameof(TurmaId), "id")]
    public class TurmaDocentePage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        public string TurmaId { get; set; } = string.Empty;

        public TurmaDocentePage() => Ui.Pagina("Turma", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            if (EscolaService.Turma(TurmaId) is not { } turma) return;
            Title = turma.Nome;

            var alunos = ProfessorService.ResumoDaTurma(turma.Id);
            var dados = ProfessorService.EntregasDaTurma(turma.Id);
            var todas = dados.SelectMany(d => d.Entregas).ToList();
            var media = EscolaService.Media(todas.Where(e => e.Nota is not null).Select(e => e.Nota!.Value));
            var pctEntregas = todas.Count == 0 ? 0 : 100 * todas.Count(e => e.Entregou) / todas.Count;
            var porCorrigir = todas.Count(e => e.Entregou && e.Nota is null);
            var risco = alunos.Where(a => a.EmRisco).ToList();
            var disciplinas = turma.Disciplinas.Where(d => d.Professor == EscolaService.NomeDocente).Select(d => d.Nome);

            // cabeçalho
            var topo = new VerticalStackLayout { Spacing = 4 };
            topo.Add(Docente.Branco(turma.Curso.ToUpperInvariant(), 12));
            topo.Add(Docente.Branco(turma.Nome, 28, true));
            topo.Add(Docente.Branco($"{turma.Ano} · {alunos.Count} alunos · {string.Join(", ", disciplinas)}"));
            _raiz.Add(Docente.Degrade(topo));

            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 8, RowSpacing = 8 };
            numeros.Add(Ui.Numero(Docente.Nota(media), "média da turma"), 0, 0);
            numeros.Add(Ui.Numero($"{pctEntregas}%", "trabalhos entregues"), 1, 0);
            numeros.Add(Ui.Numero(porCorrigir.ToString(), "por corrigir"), 0, 1);
            numeros.Add(Ui.Numero(risco.Count.ToString(), "alunos em risco"), 1, 1);
            _raiz.Add(numeros);

            // ações rápidas
            _raiz.Add(Docente.DuasColunas(
                Ui.Botao("📊 Pauta", () => Shell.Current.GoToAsync($"Pauta?turma={turma.Id}")),
                Ui.Botao("+ Trabalho", () => Shell.Current.GoToAsync($"CriarTrabalho?turma={turma.Id}"))));
            _raiz.Add(Docente.DuasColunas(
                Ui.Botao("📚 Materiais", () => Shell.Current.GoToAsync($"//Materiais?turma={turma.Id}"), contorno: true),
                Ui.Botao("📢 Aviso", () => Shell.Current.GoToAsync($"Avisos?turma={turma.Id}"), contorno: true)));

            // alunos que precisam de atenção
            var atencao = new VerticalStackLayout { Spacing = 0 };
            atencao.Add(Ui.Subtitulo(risco.Count == 0 ? "✅ Ninguém em risco" : $"⚠️ Precisam de atenção ({risco.Count})"));
            if (risco.Count == 0)
                atencao.Add(Ui.Discreto("Todos têm média positiva e menos de dois trabalhos em falta."));
            else
            {
                atencao.Add(Ui.Discreto("Média negativa ou dois ou mais trabalhos em falta."));
                foreach (var a in risco) atencao.Add(Docente.LinhaAluno(a));
            }
            _raiz.Add(Ui.Cartao(atencao));

            // temas difíceis (trabalhos feitos na app)
            var temas = ProfessorService.TemasDaTurma(todas).Take(3).ToList();
            if (temas.Count > 0)
            {
                var cartao = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("🧩 Temas mais difíceis") } };
                foreach (var r in temas)
                {
                    var barra = new ProgressBar { Progress = 0, ProgressColor = r.Percentagem >= 0.75 ? Ui.Verde : r.Percentagem >= 0.5 ? Color.FromArgb("#E0A100") : Ui.Vermelho };
                    cartao.Add(new VerticalStackLayout { Spacing = 4, Children = { Ui.Linha(Ui.Texto(r.Tema), new Label { Text = $"{r.Percentagem:P0} certas", FontFamily = "OpenSansSemibold" }), barra } });
                    _ = barra.ProgressTo(r.Percentagem, 700, Easing.CubicOut);
                }
                if (temas[0].Percentagem < 0.75)
                    cartao.Add(Ui.Texto($"💡 Vale a pena rever «{temas[0].Tema}» na próxima aula.", 14));
                _raiz.Add(Ui.Cartao(cartao));
            }

            // trabalhos
            var trab = new VerticalStackLayout { Spacing = 0, Children = { Ui.Subtitulo($"📝 Trabalhos ({dados.Count})") } };
            if (dados.Count == 0) trab.Add(Ui.Discreto("Ainda não há trabalhos nesta turma."));
            foreach (var (t, entregas) in dados)
            {
                var falta = entregas.Count(e => e.Entregou && e.Nota is null);
                var linha = Ui.Linha(
                    new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(t.Titulo), Ui.Discreto($"{t.Disciplina} · {EscolaService.Prazo(t.Entrega).Texto} · {entregas.Count(e => e.Entregou)}/{entregas.Count} entregaram") } },
                    falta > 0 ? Ui.Chip($"✏️ {falta}", Color.FromArgb("#FFC107").WithAlpha(0.3f)) : new Label { Text = "›", FontSize = 20, VerticalOptions = LayoutOptions.Center });
                linha.Padding = new Thickness(0, 9);
                var id = t.Id;
                linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Shell.Current.GoToAsync($"ProfTrabalho?id={id}")) });
                trab.Add(linha);
            }
            _raiz.Add(Ui.Cartao(trab));

            // todos os alunos
            var lista = new VerticalStackLayout { Spacing = 0, Children = { Ui.Subtitulo($"🎒 Alunos ({alunos.Count})"), Ui.Discreto("Toca num aluno para abrir a ficha.") } };
            foreach (var a in alunos.OrderBy(a => a.Nome)) lista.Add(Docente.LinhaAluno(a));
            _raiz.Add(Ui.Cartao(lista));
        }
    }

    /// <summary>Docente: ficha de um aluno — média, entregas, trabalhos em falta e notas em cada trabalho.</summary>
    [QueryProperty(nameof(TurmaId), "turma")]
    [QueryProperty(nameof(Nome), "nome")]
    public class AlunoDocentePage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        public string TurmaId { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;

        public AlunoDocentePage() => Ui.Pagina("Ficha do aluno", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var nome = Uri.UnescapeDataString(Nome);
            var resumo = ProfessorService.ResumoDaTurma(TurmaId).FirstOrDefault(a => a.Nome == nome);
            if (resumo is null) { _raiz.Add(Ui.Discreto("Aluno não encontrado nesta turma.")); return; }
            var ficha = ProfessorService.Ficha(nome, TurmaId);
            Title = nome;

            var topo = new VerticalStackLayout { Spacing = 4 };
            topo.Add(Docente.Branco($"{EscolaService.Turma(TurmaId)?.Nome ?? TurmaId} · ficha do aluno", 13));
            topo.Add(Docente.Branco(nome, 26, true));
            topo.Add(Docente.Branco($"Média {Docente.Nota(resumo.Media)} · {resumo.Entregues}/{resumo.Total} entregues" + (resumo.EmFalta > 0 ? $" · {resumo.EmFalta} em falta" : "")));
            if (resumo.EmRisco) topo.Add(Docente.Branco("⚠️ Precisa de acompanhamento", 15, true));
            _raiz.Add(Docente.Degrade(topo));

            // contacto
            if (resumo.Email.Length > 0)
            {
                var copiar = new Button { Text = "Copiar", FontSize = 13, Padding = new Thickness(12, 2), MinimumHeightRequest = 34, StyleClass = new[] { "Contorno" } };
                copiar.Clicked += async (_, _) => { await Clipboard.Default.SetTextAsync(resumo.Email); copiar.Text = "Copiado ✓"; };
                _raiz.Add(Ui.Cartao(Ui.Linha(new VerticalStackLayout { Children = { Ui.Discreto("Email"), Ui.Texto(resumo.Email) } }, copiar)));
            }

            _raiz.Add(Ui.Botao("💬 Enviar mensagem", () => MensagensPage.AbrirAsync(ChatService.IdPrivada(nome, EscolaService.NomeDocente))));

            // conselho automático
            var conselho = resumo switch
            {
                { EmFalta: >= 2 } => $"Tem {resumo.EmFalta} trabalhos em falta. Uma conversa rápida pode ajudar a perceber o que se passa.",
                { Media: < 9.5 } => "Está com média negativa. Sugere-lhe o manual da disciplina e acompanha o próximo trabalho.",
                { Media: >= 17 } => "Excelente desempenho! Pode ajudar os colegas ou ter desafios extra. 🌟",
                { Media: null } => "Ainda não tem notas nos teus trabalhos.",
                _ => "Está a acompanhar bem a matéria."
            };
            _raiz.Add(Ui.Cartao(Ui.Texto($"💡 {conselho}")));

            // trabalhos
            var lista = new VerticalStackLayout { Spacing = 0, Children = { Ui.Subtitulo("Trabalhos"), Ui.Discreto("Toca num trabalho entregue fora da app para ver a entrega, dar nota ou comentar.") } };
            foreach (var (t, e, emFalta) in ficha)
            {
                var (estado, cor) = e is not { Entregou: true } ? (emFalta ? "Em falta" : "Por entregar", emFalta ? Ui.Vermelho : Ui.Cor("Gray300", "Gray500"))
                    : e.Nota is { } n ? (EscolaService.Formatar(n), Docente.CorNota(n))
                    : ("Por corrigir", Color.FromArgb("#FFC107"));
                var linha = Ui.Linha(
                    new VerticalStackLayout { Spacing = 0, Children = { Ui.Texto(t.Titulo), Ui.Discreto($"{t.Disciplina} · {(t.Entrega is { } d ? d.ToString("dd/MM") : "sem data")}{(TarefasService.TemPerguntas(t.Id) ? " · feito na app" : "")}") } },
                    Ui.Chip(estado, cor.WithAlpha(0.3f)));
                linha.Padding = new Thickness(0, 9);
                if (e is { Entregou: true, Submissao: null })
                {
                    var trabalho = t;
                    var entrega = e;
                    linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => { if (await ProfTrabalhoPage.AcoesEntregaAsync(this, trabalho, entrega)) Construir(); }) });
                }
                lista.Add(linha);
            }
            if (ficha.Count == 0) lista.Add(Ui.Discreto("Ainda não há trabalhos nesta turma."));
            _raiz.Add(Ui.Cartao(lista));
        }
    }

    /// <summary>Docente: pauta da turma — alunos × trabalhos, com a média final, e exportação em CSV.</summary>
    [QueryProperty(nameof(TurmaId), "turma")]
    public class PautaPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        public string TurmaId { get; set; } = string.Empty;

        public PautaPage() => Ui.Pagina("Pauta", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            if (EscolaService.Turma(TurmaId) is not { } turma) return;
            Title = $"Pauta · {turma.Nome}";
            var trabalhos = ProfessorService.TrabalhosDaTurma(turma.Id);
            var alunos = ProfessorService.ResumoDaTurma(turma.Id).OrderBy(a => a.Nome).ToList();
            var fichas = alunos.ToDictionary(a => a.Nome, a => ProfessorService.Ficha(a.Nome, turma.Id));

            _raiz.Add(Ui.Titulo($"Pauta · {turma.Nome}"));
            _raiz.Add(Ui.Discreto($"{alunos.Count} alunos × {trabalhos.Count} trabalhos. «F» = em falta, «·» = por corrigir ou por entregar. Desliza para o lado para ver tudo."));

            // legenda dos trabalhos
            var legenda = new VerticalStackLayout { Spacing = 2 };
            for (var i = 0; i < trabalhos.Count; i++)
                legenda.Add(Ui.Discreto($"T{i + 1} — {trabalhos[i].Titulo} ({trabalhos[i].Disciplina})"));
            _raiz.Add(Ui.Cartao(legenda));

            // grelha
            var grelha = new Grid { ColumnSpacing = 2, RowSpacing = 2 };
            grelha.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(150)));
            for (var i = 0; i <= trabalhos.Count; i++) grelha.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(56)));
            for (var r = 0; r <= alunos.Count; r++) grelha.RowDefinitions.Add(new RowDefinition(new GridLength(40)));

            Label Celula(string texto, bool cabecalho = false, Color? fundo = null, TextAlignment alinhar = TextAlignment.Center) => new()
            {
                Text = texto, FontSize = 13, Padding = new Thickness(6, 0), LineBreakMode = LineBreakMode.TailTruncation,
                FontFamily = cabecalho ? "OpenSansSemibold" : "OpenSansRegular",
                HorizontalTextAlignment = alinhar, VerticalTextAlignment = TextAlignment.Center,
                BackgroundColor = fundo ?? (cabecalho ? Ui.Cor("Secondary", "SoftDark") : Ui.Cor("White", "CardDark"))
            };

            grelha.Add(Celula("Aluno", true, alinhar: TextAlignment.Start), 0, 0);
            for (var i = 0; i < trabalhos.Count; i++) grelha.Add(Celula($"T{i + 1}", true), i + 1, 0);
            grelha.Add(Celula("Média", true), trabalhos.Count + 1, 0);

            for (var r = 0; r < alunos.Count; r++)
            {
                var a = alunos[r];
                var nomeCel = Celula((a.EmRisco ? "⚠️ " : "") + a.Nome, alinhar: TextAlignment.Start);
                var aluno = a;
                nomeCel.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Shell.Current.GoToAsync($"AlunoDocente?turma={aluno.TurmaId}&nome={Uri.EscapeDataString(aluno.Nome)}")) });
                grelha.Add(nomeCel, 0, r + 1);
                var ficha = fichas[a.Nome];
                for (var c = 0; c < ficha.Count; c++)
                {
                    var (_, e, emFalta) = ficha[c];
                    var texto = e?.Nota is { } n ? EscolaService.Formatar(n) : emFalta ? "F" : "·";
                    var cor = e?.Nota is { } n2 ? Docente.CorNota(n2).WithAlpha(0.25f) : emFalta ? Ui.Vermelho.WithAlpha(0.2f) : null;
                    grelha.Add(Celula(texto, fundo: cor), c + 1, r + 1);
                }
                grelha.Add(new Label
                {
                    Text = Docente.Nota(a.Media), FontSize = 14, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold",
                    HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
                    TextColor = a.Media is null ? Ui.Cor("Gray500", "Gray300") : Docente.CorNota(a.Media), BackgroundColor = Ui.Cor("White", "CardDark")
                }, trabalhos.Count + 1, r + 1);
            }
            _raiz.Add(new Border { Padding = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = grelha } });

            // resumo
            var medias = alunos.Where(a => a.Media is not null).Select(a => a.Media!.Value).ToList();
            if (medias.Count > 0)
                _raiz.Add(Ui.Cartao(Ui.Texto($"📈 Média da turma {EscolaService.Formatar(medias.Average())} · {medias.Count(m => m >= 9.5)} positivas · {medias.Count(m => m < 9.5)} negativas · melhor {EscolaService.Formatar(medias.Max())}")));

            _raiz.Add(Ui.Botao("📤 Exportar pauta (CSV)", () => ExportarAsync(turma, trabalhos, alunos, fichas)));
        }

        private async Task ExportarAsync(Models.Turma turma, List<EscolaService.Trabalho> trabalhos, List<AlunoResumo> alunos,
            Dictionary<string, List<(EscolaService.Trabalho Trabalho, EntregaAluno? Entrega, bool EmFalta)>> fichas)
        {
            var linhas = new List<IEnumerable<string?>> { new[] { "Aluno" }.Concat(trabalhos.Select(t => t.Titulo)).Append("Média") };
            foreach (var a in alunos)
                linhas.Add(new[] { a.Nome }
                    .Concat(fichas[a.Nome].Select(f => f.Entrega?.Nota is { } n ? EscolaService.Formatar(n) : f.EmFalta ? "F" : ""))
                    .Append(a.Media is { } m ? EscolaService.Formatar(m) : ""));

            try
            {
                var caminho = System.IO.Path.Combine(FileSystem.CacheDirectory, $"pauta-{turma.Id}-{DateTime.Now:yyyyMMdd}.csv");
                // BOM UTF-8 para o Excel abrir os acentos bem
                await File.WriteAllTextAsync(caminho, Regras.Csv(linhas), new System.Text.UTF8Encoding(true));
                await Share.Default.RequestAsync(new ShareFileRequest { Title = $"Pauta da {turma.Nome}", File = new ShareFile(caminho) });
            }
            catch (Exception ex)
            {
                LogService.Aviso("Pauta", $"Não foi possível exportar: {ex.GetType().Name}");
                await DisplayAlertAsync("Ups", "Não foi possível exportar a pauta.", "OK");
            }
        }
    }

    /// <summary>Docente: resumo de todas as turmas (abre-se ao tocar no resumo do Perfil).</summary>
    public class DocenteResumoPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public DocenteResumoPage() => Ui.Pagina("O meu resumo", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            if (SessionService.Current is not { } conta) return;
            var turmas = EscolaService.TurmasDe(conta).ToList();
            var trabalhos = ProfessorService.TrabalhosDoDocente();
            var entregas = trabalhos.SelectMany(ProfessorService.Entregas).ToList();
            var porCorrigir = entregas.Count(e => e.Entregou && e.Nota is null);
            var materiais = EscolaService.Materiais.Count(m => m.Autor == EscolaService.NomeDocente);
            var manuais = ManuaisService.Criados.Count;
            var resumos = turmas.ToDictionary(t => t.Id, t => ProfessorService.ResumoDaTurma(t.Id));

            var topo = new VerticalStackLayout { Spacing = 4 };
            topo.Add(Docente.Branco("O MEU RESUMO", 12));
            topo.Add(Docente.Branco(EscolaService.NomeDocenteAtual, 26, true));
            topo.Add(Docente.Branco($"{turmas.Count} turmas · {resumos.Values.Sum(r => r.Count)} alunos · {trabalhos.Count} trabalhos"));
            _raiz.Add(Docente.Degrade(topo));

            var numeros = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) }, ColumnSpacing = 8, RowSpacing = 8 };
            numeros.Add(Ui.Numero(porCorrigir.ToString(), "por corrigir"), 0, 0);
            numeros.Add(Ui.Numero(resumos.Values.Sum(r => r.Count(a => a.EmRisco)).ToString(), "alunos em risco"), 1, 0);
            numeros.Add(Ui.Numero(materiais.ToString(), "materiais criados"), 0, 1);
            numeros.Add(Ui.Numero(manuais.ToString(), "manuais escritos"), 1, 1);
            _raiz.Add(numeros);

            foreach (var t in turmas)
            {
                var r = resumos[t.Id];
                var media = EscolaService.Media(r.Where(a => a.Media is not null).Select(a => a.Media!.Value));
                var conteudo = new VerticalStackLayout { Spacing = 4 };
                conteudo.Add(Ui.Linha(Ui.Subtitulo(t.Nome), Ui.Chip($"média {Docente.Nota(media)}", Docente.CorNota(media).WithAlpha(0.3f))));
                conteudo.Add(Ui.Discreto($"{t.Ano} · {r.Count} alunos · {r.Count(a => a.EmRisco)} em risco"));
                conteudo.Add(new Label { Text = "Abrir turma ›", FontSize = 13, FontFamily = "OpenSansSemibold", TextColor = Ui.Verde });
                var id = t.Id;
                _raiz.Add(Docente.Tocavel(conteudo, () => Shell.Current.GoToAsync($"TurmaDocente?id={id}")));
            }

            _raiz.Add(Ui.Botao("✏️ Trabalhos e notas", () => Shell.Current.GoToAsync("ProfTrabalhos")));
            _raiz.Add(Ui.Botao("📖 Os meus manuais", () => Shell.Current.GoToAsync("MeusManuais"), contorno: true));
        }
    }
}
