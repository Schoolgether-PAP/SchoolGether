using Microsoft.Maui.Controls.Shapes;
using schoolgether.Services;

namespace schoolgether.Controls
{
    /// <summary>Menu lateral animado que desliza da direita, com atalhos por perfil.</summary>
    public class MenuPage : ContentPage
    {
        private readonly BoxView _fundo;
        private readonly Border _painel;
        private readonly VerticalStackLayout _itens;
        private bool _aFechar;

        private static Color Cor(string claro, string escuro) =>
            (Color)Application.Current!.Resources[Application.Current.RequestedTheme == AppTheme.Dark ? escuro : claro];

        public MenuPage()
        {
            Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);
            BackgroundColor = Colors.Transparent;

            _fundo = new BoxView { Color = Colors.Black, Opacity = 0 };
            _fundo.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await FecharAsync()) });

            var conta = SessionService.Current;
            var role = conta?.Role ?? "aluno";

            // cartão do utilizador no topo, com a cor de destaque
            var cabecalho = new Border
            {
                Padding = new Thickness(20, 56, 20, 22),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0, 0, 28, 0) },
                Background = new LinearGradientBrush(new GradientStopCollection
                {
                    new(Cor("Accent", "PrimaryDark"), 0f),
                    new(Cor("Secondary", "SoftDark"), 1f)
                }, new Point(0, 0), new Point(1, 1)),
                Content = new Grid
                {
                    ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) },
                    ColumnSpacing = 14,
                    Children =
                    {
                        new Border
                        {
                            WidthRequest = 60, HeightRequest = 60, StrokeThickness = 3, Stroke = Colors.White,
                            StrokeShape = new RoundRectangle { CornerRadius = 30 },
                            BackgroundColor = Cor("White", "CardDark"),
                            Content = new Label { Text = conta?.Inicial ?? "?", FontSize = 24, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, TextColor = Cor("Heading", "TextDark") }
                        }
                    }
                }
            };
            ((Grid)cabecalho.Content).Add(new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center,
                Spacing = 2,
                Children =
                {
                    new Label { Text = Saudacao(), FontSize = 13, TextColor = Cor("Heading", "TextDark"), Opacity = 0.8 },
                    new Label { Text = conta?.Nome ?? "Visitante", FontSize = 20, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", TextColor = Cor("Heading", "TextDark"), LineBreakMode = LineBreakMode.TailTruncation },
                    new Label { Text = conta?.Rotulo ?? string.Empty, FontSize = 13, TextColor = Cor("Heading", "TextDark"), Opacity = 0.8 }
                }
            }, 1);

            _itens = new VerticalStackLayout { Spacing = 4, Padding = new Thickness(12, 16) };

            if (PlataformaService.EmModoSuporte)
            {
                _itens.Add(Seccao("Acesso assistido"));
                _itens.Add(Item("🛟", "Sair do painel da escola", "#F44336", null, acao: SairModoSuporteAsync, perigo: true));
            }

            _itens.Add(Seccao("Atalhos"));
            if (role == "suporte")
                _itens.Add(Item("🛟", "Painel de suporte", "#00BCD4", "//Suporte", AjudaService.PorResponder is > 0 and var pr ? pr.ToString() : null));
            else
                _itens.Add(Item("👤", "O meu perfil", "#4CAF50", AppShell.RotaPerfil));

            if (role == "suporte")
            {
                // o suporte só tem o seu painel
            }
            else if (role == "instituicao")
            {
                _itens.Add(Item("📊", "Painel", "#2196F3", "//Painel"));
                _itens.Add(Item("📈", "Desempenho da escola", "#63903B", "DesempenhoEscola"));
                _itens.Add(Item("📅", "Calendário", "#2196F3", "CalendarioEscola"));
                _itens.Add(Item("🧑‍🏫", "Professores", "#FF9800", "//Professores"));
                _itens.Add(Item("🎒", "Alunos", "#9C27B0", "//Alunos"));
                _itens.Add(Item("📢", "Avisos", "#E91E63", "Avisos"));
                _itens.Add(Item("📅", "Eventos propostos", "#2196F3", "EventosPropostos", ProfessorService.PropostasPendentes.Count is > 0 and var ep ? ep.ToString() : null));
                _itens.Add(Seccao("Gestão"));
                _itens.Add(Item("🌐", "Rede de partilha", "#4CAF50", "RedePartilha"));
                _itens.Add(Item("💳", "Plano e faturação", "#3F51B5", "Plano", PlataformaService.PromocoesPara(EscolaService.Instituicao).Count is > 0 and var n ? $"{n} 🎁" : null));
                _itens.Add(Item("⚖️", "Sanções", "#795548", "Sancoes"));
                _itens.Add(Item("🛟", "Suporte e opinião", "#00BCD4", "SuporteOpiniao"));
            }
            else
            {
                _itens.Add(Item("💬", "Mensagens", "#503465", "Mensagens", ChatService.PorLer is > 0 and var ml ? ml.ToString() : null));
                _itens.Add(Item("📅", "Calendário", "#2196F3", "//Calendario"));
                _itens.Add(Item("📚", "Materiais", "#FF9800", "//Materiais"));
                _itens.Add(Item("📖", "Biblioteca e manuais", "#9C27B0", "Biblioteca"));
                if (role == "docente")
                {
                    var porCorrigir = ProfessorService.TrabalhosDoDocente()
                        .Sum(t => ProfessorService.Entregas(t).Count(e => e.Entregou && e.Nota is null));
                    _itens.Add(Item("✏️", "Trabalhos e notas", "#E91E63", "ProfTrabalhos", porCorrigir > 0 ? porCorrigir.ToString() : null));
                    _itens.Add(Item("📢", "Avisos", "#00BCD4", "Avisos"));
                    _itens.Add(Item("🔑", "Disciplinas opcionais", "#9C27B0", "ProfOpcionais"));
                    _itens.Add(Item("❓", "Dúvidas dos alunos", "#63903B", "DuvidasDocente", AlunoService.DuvidasDoDocente().Count(d => d.Resposta is null) is > 0 and var dq ? dq.ToString() : null));
                    _itens.Add(Item("📖", "Os meus manuais", "#63903B", "MeusManuais", ManuaisService.Criados.Count is > 0 and var nm ? nm.ToString() : null));
                    _itens.Add(Item("🗓️", "Propor evento", "#2196F3", "ProporEvento"));
                    _itens.Add(Item("📊", "O meu resumo", "#503465", "DocenteResumo"));
                }
                if (role == "aluno")
                {
                    var pendentes = EscolaService.TrabalhosDoAluno.Count(t => !EscolaService.Entregues.Contains(t.Id));
                    _itens.Add(Item("📝", "Os meus trabalhos", "#E91E63", "Trabalhos", pendentes > 0 ? pendentes.ToString() : null));
                    _itens.Add(Item("📢", "Avisos", "#00BCD4", "AvisosAluno", AlunoService.AvisosNovos is > 0 and var av ? av.ToString() : null));
                    _itens.Add(Item("❓", "Dúvidas ao professor", "#63903B", "Duvidas", AlunoService.RespostasNovas is > 0 and var rn ? rn.ToString() : null));
                    _itens.Add(Item("➕", "Adicionar disciplina", "#9C27B0", "AdicionarDisciplina"));
                    _itens.Add(Item("🔔", "Lembretes de prazos", "#FFC107", null, LembretesService.Ativos ? "ligados" : "desligados", acao: AlternarLembretesAsync));
                    _itens.Add(Seccao("Evolução"));
                    _itens.Add(Item("📈", "O meu progresso", "#2196F3", "Progresso"));
                    _itens.Add(Item("🏅", "Conquistas", "#FF9800", "Conquistas", $"nv {ConquistasService.NivelAtual.Numero}"));
                    _itens.Add(Item("🎓", "Portefólio", "#4CAF50", "Portefolio"));
                    _itens.Add(Item("🔒", "Leitura offline", "#607D8B", "Offline", OfflineService.Copias.Count is > 0 and var c ? c.ToString() : null));
                }
            }

            _itens.Add(Seccao("Preferências"));
            _itens.Add(LinhaTema());

            _itens.Add(Seccao("Mais"));
            if (role != "suporte")
            {
                _itens.Add(Item("🙋", "Pedir ajuda", "#00BCD4", "Ajuda", AjudaService.RespostasPorVer is > 0 and var ra ? ra.ToString() : null));
                _itens.Add(Item("🔒", "Privacidade e dados", "#607D8B", "Privacidade"));
            }
            _itens.Add(Item("💡", "Dicas", "#FFC107", null, acao: MostrarAjudaAsync));
            _itens.Add(Item("🚪", "Terminar sessão", "#F44336", null, acao: SairAsync, perigo: true));

            _painel = new Border
            {
                WidthRequest = 310,
                HorizontalOptions = LayoutOptions.End,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(28, 0, 28, 0) },
                BackgroundColor = Cor("White", "CardDark"),
                Shadow = new Shadow { Brush = Colors.Black, Opacity = 0.35f, Radius = 24, Offset = new Point(-4, 0) },
                TranslationX = 340,
                Content = new Grid
                {
                    RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
                    Children = { cabecalho }
                }
            };
            var grelha = (Grid)_painel.Content;
            grelha.Add(new ScrollView { Content = _itens }, 0, 1);
            grelha.Add(new Label { Text = "SchoolGether · feito para a escola 💚", FontSize = 12, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 8, 0, 24), TextColor = Cor("Gray500", "Gray300") }, 0, 2);

            var swipe = new SwipeGestureRecognizer { Direction = SwipeDirection.Right };
            swipe.Swiped += async (_, _) => await FecharAsync();
            _painel.GestureRecognizers.Add(swipe);

            Content = new Grid { Children = { _fundo, _painel } };
        }

        private static string Saudacao() => DateTime.Now.Hour switch
        {
            < 12 => "Bom dia 👋",
            < 20 => "Boa tarde 👋",
            _ => "Boa noite 🌙"
        };

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            foreach (var v in _itens.Children.OfType<VisualElement>()) { v.Opacity = 0; v.TranslationX = 30; }
            _ = _fundo.FadeToAsync(0.45, 220);
            await _painel.TranslateToAsync(0, 0, 320, Easing.CubicOut);

            // entrada em cascata dos itens
            var atraso = 0;
            foreach (var v in _itens.Children.OfType<VisualElement>())
            {
                var el = v;
                var a = atraso;
                _ = Task.Delay(a).ContinueWith(_ => MainThread.BeginInvokeOnMainThread(() =>
                {
                    _ = el.FadeToAsync(1, 200);
                    _ = el.TranslateToAsync(0, 0, 260, Easing.CubicOut);
                }));
                atraso += 35;
            }
        }

        protected override bool OnBackButtonPressed()
        {
            _ = FecharAsync();
            return true;
        }

        private async Task FecharAsync()
        {
            if (_aFechar) return;
            _aFechar = true;
            _ = _fundo.FadeToAsync(0, 200);
            await _painel.TranslateToAsync(340, 0, 240, Easing.CubicIn);
            await Navigation.PopModalAsync(false);
        }

        private static Label Seccao(string texto) => new()
        {
            Text = texto.ToUpperInvariant(),
            FontSize = 11,
            FontFamily = "OpenSansSemibold",
            CharacterSpacing = 1.5,
            Margin = new Thickness(10, 14, 0, 4),
            TextColor = Cor("Gray500", "Gray300")
        };

        private static Border Icone(string emoji, string cor) => new()
        {
            WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, Shadow = null,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            BackgroundColor = Color.FromArgb(cor).WithAlpha(0.18f),
            Content = new Label { Text = emoji, FontSize = 19, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };

        private View Item(string emoji, string texto, string cor, string? rota, string? badge = null, Func<Task>? acao = null, bool perigo = false)
        {
            var linha = new Grid
            {
                ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
                ColumnSpacing = 14,
                Padding = new Thickness(10, 8),
                Children = { Icone(emoji, cor) }
            };
            linha.Add(new Label
            {
                Text = texto, FontSize = 16, VerticalOptions = LayoutOptions.Center,
                FontFamily = "OpenSansSemibold",
                TextColor = perigo ? Cor("ErrorLight", "ErrorDark") : Cor("Heading", "TextDark")
            }, 1);
            linha.Add(badge is null
                ? new Label { Text = "›", FontSize = 22, VerticalOptions = LayoutOptions.Center, TextColor = Cor("Gray300", "Gray500") }
                : new Border
                {
                    Padding = new Thickness(9, 2), StrokeThickness = 0, VerticalOptions = LayoutOptions.Center,
                    StrokeShape = new RoundRectangle { CornerRadius = 10 }, BackgroundColor = Color.FromArgb(cor),
                    Content = new Label { Text = badge, FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Colors.White }
                }, 2);

            var caixa = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, BackgroundColor = Colors.Transparent, Content = linha };
            caixa.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    caixa.BackgroundColor = Color.FromArgb(cor).WithAlpha(0.12f);
                    await Animacoes.ToqueAsync(caixa);
                    if (acao is not null) { await acao(); caixa.BackgroundColor = Colors.Transparent; return; }
                    await FecharAsync();
                    if (rota is not null) await Shell.Current.GoToAsync(rota);
                })
            });
            return caixa;
        }

        private View LinhaTema()
        {
            var escuro = Application.Current?.RequestedTheme == AppTheme.Dark;
            var icone = Icone(escuro ? "🌙" : "☀️", "#673AB7");
            var interruptor = new Switch { IsToggled = escuro, VerticalOptions = LayoutOptions.Center, OnColor = Cor("Accent", "PrimaryDark") };
            interruptor.Toggled += async (_, e) =>
            {
                await icone.RotateToAsync(icone.Rotation + 360, 400, Easing.CubicOut);
                ThemeService.Apply(e.Value ? ThemeChoice.Escuro : ThemeChoice.Claro);
                await FecharAsync();
            };
            var linha = new Grid
            {
                ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
                ColumnSpacing = 14,
                Padding = new Thickness(10, 8),
                Children = { icone }
            };
            linha.Add(new Label { Text = "Modo escuro", FontSize = 16, FontFamily = "OpenSansSemibold", VerticalOptions = LayoutOptions.Center, TextColor = Cor("Heading", "TextDark") }, 1);
            linha.Add(interruptor, 2);
            return linha;
        }

        private async Task AlternarLembretesAsync()
        {
            LembretesService.Ativos = !LembretesService.Ativos;
            if (LembretesService.Ativos) await LembretesService.PedirPermissaoAsync();
            await DisplayAlertAsync("Lembretes de prazos", LembretesService.Ativos
                ? "Ligados: recebes uma notificação 24 horas antes de cada entrega."
                : "Desligados: deixas de receber notificações de prazos.", "OK");
            await FecharAsync();
        }

        private async Task MostrarAjudaAsync() =>
            await DisplayAlertAsync("Dicas",
                "• Toca na tua inicial para abrir o perfil.\n• Puxa a lista para baixo para atualizar.\n• Desliza os cartões do topo para os lados.\n• No calendário, escolhe um dia para ver os eventos.",
                "Percebi");

        private async Task SairModoSuporteAsync()
        {
            PlataformaService.SairDoModoSuporte();
            await FecharAsync();
            await Shell.Current.GoToAsync("//Suporte");
        }

        private async Task SairAsync()
        {
            if (!await DisplayAlertAsync("Terminar sessão", "Queres mesmo sair?", "Sair", "Cancelar"))
                return;
            SessionService.Clear();
            await FecharAsync();
            await Shell.Current.GoToAsync("//Login");
        }
    }
}
