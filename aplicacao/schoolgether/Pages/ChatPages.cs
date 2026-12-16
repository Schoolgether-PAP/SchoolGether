using Microsoft.Maui.Controls.Shapes;
using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Mensagens: grupos das turmas e conversas privadas entre professor e aluno.</summary>
    public class MensagensPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public MensagensPage() => Ui.Pagina("Mensagens", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var docente = ChatService.SouDocente;
            _raiz.Add(Ui.Titulo("Mensagens 💬"));
            _raiz.Add(Ui.Discreto(docente ? "Fala com as tuas turmas ou com um aluno em privado." : "Fala com os teus professores em privado ou com a turma toda."));
            if (docente) _raiz.Add(Ui.Botao("+ Nova conversa com um aluno", NovaAsync));

            var conversas = ChatService.Conversas();
            Seccao(docente ? "Alunos" : "Professores", conversas.Where(c => !c.Grupo).ToList(), "Ainda não há conversas com alunos.");
            Seccao("Grupos da turma", conversas.Where(c => c.Grupo).ToList(), "Não tens turmas.");
        }

        private void Seccao(string titulo, List<Conversa> conversas, string vazio)
        {
            _raiz.Add(Ui.Subtitulo(titulo));
            if (conversas.Count == 0) _raiz.Add(Ui.Cartao(Ui.Discreto(vazio)));
            foreach (var c in conversas) _raiz.Add(Linha(c));
        }

        private static View Linha(Conversa c)
        {
            var ultima = c.Ultima switch
            {
                null => c.Detalhe,
                { Apagada: true } => "Mensagem apagada",
                var m => $"{(ChatService.Minha(m) ? "Tu: " : c.Grupo ? $"{m.Autor}: " : "")}{m.Texto.ReplaceLineEndings(" ")}"
            };
            var resumo = Ui.Discreto(ultima);
            resumo.MaxLines = 1;
            resumo.LineBreakMode = LineBreakMode.TailTruncation;

            var direita = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
            if (c.Ultima is { } u)
            {
                var quando = Ui.Discreto(InstituicaoService.QuandoTexto(u.Quando));
                quando.FontSize = 12;
                direita.Add(quando);
            }
            if (c.PorLer > 0)
            {
                var chip = Ui.Chip(c.PorLer.ToString(), Ui.Verde.WithAlpha(0.35f));
                chip.HorizontalOptions = LayoutOptions.End;
                direita.Add(chip);
            }

            var grelha = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 12 };
            grelha.Add(new Border
            {
                WidthRequest = 44, HeightRequest = 44, StrokeThickness = 0, Shadow = null, VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                BackgroundColor = Ui.Cor("Secondary", "SoftDark"),
                Content = new Label { Text = c.Grupo ? "👥" : c.Titulo[..1], FontSize = 18, FontFamily = "OpenSansSemibold", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
            }, 0);
            grelha.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { new Label { Text = c.Titulo, FontSize = 16, FontFamily = "OpenSansSemibold", LineBreakMode = LineBreakMode.TailTruncation }, resumo } }, 1);
            grelha.Add(direita, 2);

            var cartao = Ui.Cartao(grelha);
            cartao.Padding = 14;
            SemanticProperties.SetDescription(cartao, $"{c.Titulo}. {ultima}.{(c.PorLer > 0 ? $" {c.PorLer} por ler." : "")}");
            cartao.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => { await Animacoes.ToqueAsync(cartao); await AbrirAsync(c.Id); }) });
            return cartao;
        }

        public static Task AbrirAsync(string id) => Shell.Current.GoToAsync($"Chat?id={Uri.EscapeDataString(id)}");

        private async Task NovaAsync()
        {
            var turmas = EscolaService.TurmasDe(SessionService.Current!).ToList();
            var nome = await DisplayActionSheetAsync("De que turma é o aluno?", "Cancelar", null, turmas.Select(t => t.Nome).ToArray());
            if (turmas.FirstOrDefault(t => t.Nome == nome) is not { } turma) return;
            var alunos = ProfessorService.ResumoDaTurma(turma.Id).Select(a => a.Nome).OrderBy(n => n).ToArray();
            var aluno = await DisplayActionSheetAsync(turma.Nome, "Cancelar", null, alunos);
            if (alunos.Contains(aluno)) await AbrirAsync(ChatService.IdPrivada(aluno!, EscolaService.NomeDocente));
        }
    }

    /// <summary>Uma conversa: balões por dia e a caixa para escrever em baixo.</summary>
    [QueryProperty(nameof(ConversaId), "id")]
    public class ChatPage : ContentPage
    {
        private readonly VerticalStackLayout _lista = new() { Spacing = 6, Padding = new Thickness(16, 12) };
        private readonly ScrollView _rolo;
        private readonly Editor _texto = new() { Placeholder = "Escreve uma mensagem…", AutoSize = EditorAutoSizeOption.TextChanges, MaximumHeightRequest = 130, MaxLength = ChatService.MaximoCarateres };
        private readonly Label _detalhe = Ui.Discreto(string.Empty);
        private readonly Grid _barra;
        private string _id = string.Empty;

        public string ConversaId { get => _id; set => _id = Uri.UnescapeDataString(value ?? string.Empty); }

        public ChatPage()
        {
            Title = "Conversa";
            Shell.SetTabBarIsVisible(this, false);
            _detalhe.HorizontalTextAlignment = TextAlignment.Center;
            _detalhe.Margin = new Thickness(16, 10, 16, 0);
            _rolo = new ScrollView { Content = _lista };
            SemanticProperties.SetDescription(_texto, "Escreve uma mensagem");

            var enviar = Ui.Botao("➤", EnviarAsync);
            SemanticProperties.SetDescription(enviar, "Enviar mensagem");
            enviar.WidthRequest = 52;
            enviar.Padding = 0;
            enviar.VerticalOptions = LayoutOptions.End;
            _barra = new Grid
            {
                ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 8, Padding = new Thickness(12, 8, 12, 12),
                BackgroundColor = Ui.Cor("White", "CardDark")
            };
            _barra.Add(Ui.Campo(_texto), 0);
            _barra.Add(enviar, 1);

            // SafeAreaEdges.All inclui o teclado: a caixa de escrever sobe com ele
            var grelha = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, SafeAreaEdges = SafeAreaEdges.All };
            grelha.Add(_detalhe, 0, 0);
            grelha.Add(_rolo, 0, 1);
            grelha.Add(_barra, 0, 2);
            Content = grelha;
            _rolo.SizeChanged += (_, _) => IrParaOFim(false);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            EncolherComTeclado(true);
            var c = ChatService.Obter(_id);
            _barra.IsVisible = c is not null;
            if (c is null) { _detalhe.Text = "Esta conversa não está disponível."; _lista.Clear(); return; }
            Title = c.Titulo;
            _detalhe.Text = c.Grupo ? "👥 Todos os alunos da turma e o professor veem estas mensagens." : $"🔒 {c.Detalhe} · conversa privada";
            Mostrar();
            ChatService.MarcarVista(_id);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            EncolherComTeclado(false);
        }

        // por omissão o Android empurra a página toda quando o teclado abre, e o topo da conversa sai do ecrã
        private void EncolherComTeclado(bool encolher)
        {
#if ANDROID
            if (Platform.CurrentActivity?.Window is not { } janela) return;
            if (encolher)
            {
                _tecladoAntes ??= janela.Attributes?.SoftInputMode;
                janela.SetSoftInputMode(Android.Views.SoftInput.AdjustResize);
            }
            else if (_tecladoAntes is { } antes)
            {
                janela.SetSoftInputMode(antes);
                _tecladoAntes = null;
            }
#endif
        }
#if ANDROID
        private Android.Views.SoftInput? _tecladoAntes;
#endif

        private void Mostrar()
        {
            _lista.Clear();
            var mensagens = ChatService.Mensagens(_id);
            if (mensagens.Count == 0)
            {
                var vazio = Ui.Discreto("Ainda não há mensagens. Escreve a primeira! 👋");
                vazio.HorizontalTextAlignment = TextAlignment.Center;
                vazio.Margin = new Thickness(0, 40);
                _lista.Add(vazio);
            }
            DateTime? dia = null;
            var ultimaMinha = mensagens.LastOrDefault(ChatService.Minha);
            foreach (var m in mensagens)
            {
                if (dia != m.Quando.Date)
                {
                    dia = m.Quando.Date;
                    var separador = Ui.Chip(Regras.DiaTexto(m.Quando, DateTime.Now));
                    separador.HorizontalOptions = LayoutOptions.Center;
                    separador.Margin = new Thickness(0, 8);
                    _lista.Add(separador);
                }
                _lista.Add(Balao(m, m == ultimaMinha && ChatService.Lida(_id, m)));
            }
            IrParaOFim(false);
        }

        private View Balao(MensagemChat m, bool lida)
        {
            var minha = ChatService.Minha(m);
            var cor = minha ? Ui.Cor("White", "PrimaryDarkText") : Ui.Cor("TextLight", "TextDark");
            var conteudo = new VerticalStackLayout { Spacing = 2 };
            if (!minha && _id.StartsWith("t|"))
                conteudo.Add(new Label { Text = m.DoDocente ? $"🧑‍🏫 {m.Autor}" : m.Autor, FontSize = 13, FontFamily = "OpenSansSemibold", TextColor = cor });
            conteudo.Add(new Label { Text = m.Apagada ? "Mensagem apagada" : m.Texto, FontSize = 15, TextColor = cor, FontAttributes = m.Apagada ? FontAttributes.Italic : FontAttributes.None });
            conteudo.Add(new Label { Text = $"{m.Quando:HH:mm}{(lida ? " · lida" : "")}", FontSize = 11, TextColor = cor, Opacity = 0.75, HorizontalOptions = LayoutOptions.End });

            var balao = new Border
            {
                Padding = new Thickness(14, 8), StrokeThickness = 0, Shadow = null, MaximumWidthRequest = 290,
                HorizontalOptions = minha ? LayoutOptions.End : LayoutOptions.Start,
                StrokeShape = new RoundRectangle { CornerRadius = minha ? new CornerRadius(18, 18, 18, 4) : new CornerRadius(18, 18, 4, 18) },
                BackgroundColor = minha ? Ui.Cor("Primary", "PrimaryDark") : Ui.Cor("Secondary", "SoftDark"),
                Content = conteudo
            };
            if (!m.Apagada)
                balao.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await OpcoesAsync(m)) });
            return balao;
        }

        private async Task OpcoesAsync(MensagemChat m)
        {
            var escolha = await DisplayActionSheetAsync("Mensagem", "Cancelar", ChatService.PodeApagar(_id, m) ? "Apagar" : null, "Copiar");
            if (escolha == "Copiar") await Clipboard.Default.SetTextAsync(m.Texto);
            if (escolha == "Apagar") { ChatService.Apagar(_id, m.Id); Mostrar(); }
        }

        private Task EnviarAsync()
        {
            if (string.IsNullOrWhiteSpace(_texto.Text)) return Task.CompletedTask;
            ChatService.Enviar(_id, _texto.Text);
            _texto.Text = string.Empty;
            Mostrar();
            return Task.CompletedTask;
        }

        private void IrParaOFim(bool animar) =>
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () => _ = _rolo.ScrollToAsync(0, Math.Max(0, _lista.Height - _rolo.Height), animar));
    }
}
