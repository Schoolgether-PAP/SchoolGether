using Microsoft.Maui.Controls.Shapes;
using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Índice de um manual: capa, progresso, capítulos com as suas páginas e desafios.</summary>
    [QueryProperty(nameof(TituloManual), "titulo")]
    public class ManualPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        public string TituloManual { get; set; } = string.Empty;

        public ManualPage()
        {
            Ui.Pagina("Manual", _raiz, this);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Mostrar()
        {
            _raiz.Clear();
            var manual = ManuaisService.Para(Uri.UnescapeDataString(TituloManual));
            if (manual is null)
            {
                _raiz.Add(Ui.Titulo("Manual"));
                _raiz.Add(Ui.Discreto("Este livro ainda não tem conteúdo na app."));
                return;
            }

            Title = manual.Disciplina;
            var lidas = ManuaisService.Lidas(manual);
            var progresso = ManuaisService.Progresso(manual);

            // capa
            var capa = new Border
            {
                Padding = new Thickness(22, 26),
                StrokeThickness = 0,
                Background = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb("#503465"), 0),
                    new GradientStop(Color.FromArgb("#9475B5"), 1)
                }, new Point(0, 0), new Point(1, 1)),
                Content = new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label { Text = $"📘 {manual.Disciplina}".ToUpperInvariant(), FontSize = 12, CharacterSpacing = 1, TextColor = Color.FromArgb("#D9C7EB"), FontFamily = "OpenSansSemibold" },
                        new Label { Text = manual.Titulo, FontSize = 26, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", TextColor = Colors.White },
                        new Label { Text = manual.Descricao, FontSize = 15, TextColor = Color.FromArgb("#F1E9F8") },
                        new Label { Text = $"{manual.Capitulos.Length} {(manual.Capitulos.Length == 1 ? "capítulo" : "capítulos")} · {manual.TotalPaginas} {(manual.TotalPaginas == 1 ? "página" : "páginas")} · {lidas.Count} {(lidas.Count == 1 ? "lida" : "lidas")}", FontSize = 13, TextColor = Color.FromArgb("#D9C7EB"), Margin = new Thickness(0, 6, 0, 0) },
                        new ProgressBar { Progress = progresso, ProgressColor = Color.FromArgb("#AACE91") }
                    }
                }
            };
            _raiz.Add(capa);

            var continuar = progresso switch { 0 => "▶ Começar a ler", >= 1 => "↺ Ler outra vez", _ => "▶ Continuar a ler" };
            var inicio = progresso is > 0 and < 1 ? Math.Min(ManuaisService.Ultima(manual) + 1, manual.TotalPaginas - 1) : 0;
            _raiz.Add(Ui.Botao(continuar, () => Shell.Current.GoToAsync($"ManualLeitor?titulo={Uri.EscapeDataString(manual.Titulo)}&pagina={inicio}")));

            var indice = 0;
            for (var c = 0; c < manual.Capitulos.Length; c++)
            {
                var cap = manual.Capitulos[c];
                var lista = new VerticalStackLayout { Spacing = 4 };
                var lidasCap = Enumerable.Range(indice, cap.Paginas.Length).Count(lidas.Contains);
                lista.Add(Ui.Linha(
                    new Label { Text = $"{cap.Emoji}  Capítulo {c + 1} · {cap.Titulo}", Style = Ui.Estilo("CardTitle"), FontSize = 17 },
                    Ui.Chip(lidasCap == cap.Paginas.Length ? "✓ lido" : $"{lidasCap}/{cap.Paginas.Length}")));

                foreach (var pag in cap.Paginas)
                {
                    var i = indice++;
                    var linha = Ui.Linha(
                        new Label { Text = $"{(lidas.Contains(i) ? "✅" : "📄")}  {pag.Titulo}", FontSize = 15, VerticalOptions = LayoutOptions.Center },
                        new Label { Text = $"p. {i + 1}", Style = Ui.Estilo("Muted"), FontSize = 12, VerticalOptions = LayoutOptions.Center });
                    linha.Padding = new Thickness(0, 8);
                    var toque = new TapGestureRecognizer();
                    toque.Tapped += async (_, _) => await Shell.Current.GoToAsync($"ManualLeitor?titulo={Uri.EscapeDataString(manual.Titulo)}&pagina={i}");
                    linha.GestureRecognizers.Add(toque);
                    lista.Add(linha);
                }

                if (cap.Teste is { } desafio)
                {
                    var feito = ManuaisService.DesafioFeito(manual, c);
                    var capIndice = c;
                    var b = Ui.Botao(feito ? "🏆 Desafio concluído — repetir" : "🎯 Fazer o desafio do capítulo",
                        () => DesafioAsync(this, manual, capIndice, desafio), contorno: true);
                    b.Margin = new Thickness(0, 6, 0, 0);
                    lista.Add(b);
                }
                _raiz.Add(Ui.Cartao(lista));
            }
        }

        public static async Task DesafioAsync(Page pagina, Manual manual, int capitulo, Desafio p)
        {
            var escolha = await pagina.DisplayActionSheetAsync($"🎯 {p.Texto}", "Cancelar", null, p.Opcoes);
            var i = Array.IndexOf(p.Opcoes, escolha);
            if (i < 0) return;
            if (i == p.Certa)
            {
                ManuaisService.MarcarDesafio(manual, capitulo);
                await pagina.DisplayAlertAsync("🎉 Certo!", p.Explicacao, "Boa!");
            }
            else
                await pagina.DisplayAlertAsync("Quase…", $"A resposta certa é «{p.Opcoes[p.Certa]}».\n\n{p.Explicacao}", "Percebi");
        }
    }

    /// <summary>Leitor de um manual, página a página, com navegação por botões ou deslizando o dedo.</summary>
    [QueryProperty(nameof(TituloManual), "titulo")]
    [QueryProperty(nameof(PaginaInicial), "pagina")]
    public class ManualLeitorPage : ContentPage
    {
        private readonly VerticalStackLayout _conteudo = new() { Padding = new Thickness(22, 20, 22, 30), Spacing = 14 };
        private readonly Label _contador = new() { FontSize = 13, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        private readonly ProgressBar _barra = new() { ProgressColor = Ui.Verde };
        private readonly Button _anterior = new() { Text = "‹ Anterior", StyleClass = new[] { "Contorno" }, Padding = new Thickness(12, 6) };
        private readonly Button _seguinte = new() { Text = "Seguinte ›", Padding = new Thickness(12, 6) };
        private readonly ScrollView _scroll;
        private Manual? _manual;
        private List<(Capitulo Capitulo, Pagina Pagina, int Indice)> _paginas = new();
        private int _atual;

        public string TituloManual { get; set; } = string.Empty;
        public string PaginaInicial { get; set; } = "0";

        public ManualLeitorPage()
        {
            Title = "Leitura";
            Shell.SetTabBarIsVisible(this, false);
            _scroll = new ScrollView { Content = _conteudo };

            var rodape = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 10, Padding = new Thickness(16, 10, 16, 14) };
            rodape.Add(_anterior, 0);
            rodape.Add(_contador, 1);
            rodape.Add(_seguinte, 2);
            _anterior.Clicked += async (_, _) => await IrParaAsync(_atual - 1);
            _seguinte.Clicked += async (_, _) => await SeguinteAsync();

            var grelha = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
            grelha.Add(_barra, 0, 0);
            grelha.Add(_scroll, 0, 1);
            grelha.Add(new Border { Content = rodape, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(20, 20, 0, 0) } }, 0, 2);
            Content = grelha;

            var paraEsquerda = new SwipeGestureRecognizer { Direction = SwipeDirection.Left };
            paraEsquerda.Swiped += async (_, _) => await SeguinteAsync();
            var paraDireita = new SwipeGestureRecognizer { Direction = SwipeDirection.Right };
            paraDireita.Swiped += async (_, _) => await IrParaAsync(_atual - 1);
            _conteudo.GestureRecognizers.Add(paraEsquerda);
            _conteudo.GestureRecognizers.Add(paraDireita);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _manual = ManuaisService.Para(Uri.UnescapeDataString(TituloManual));
            if (_manual is null) { await Shell.Current.GoToAsync(".."); return; }
            _paginas = _manual.Todas().ToList();
            Title = _manual.Disciplina;
            await IrParaAsync(int.TryParse(PaginaInicial, out var p) ? p : 0, animar: false);
        }

        private async Task SeguinteAsync()
        {
            if (_manual is null) return;
            var (cap, _, indice) = _paginas[_atual];
            var ultimaDoCapitulo = indice == _paginas.Last(x => x.Capitulo == cap).Indice;

            // no fim de cada capítulo, propõe o desafio
            if (ultimaDoCapitulo && cap.Teste is { } desafio)
            {
                var c = Array.IndexOf(_manual.Capitulos, cap);
                if (!ManuaisService.DesafioFeito(_manual, c)
                    && await DisplayAlertAsync("🎯 Fim do capítulo", $"Terminaste «{cap.Titulo}». Queres responder ao desafio?", "Sim, bora!", "Agora não"))
                    await ManualPage.DesafioAsync(this, _manual, c, desafio);
            }

            if (_atual == _paginas.Count - 1)
            {
                await DisplayAlertAsync("📘 Manual terminado!", $"Leste todas as páginas de «{_manual.Titulo}». Excelente trabalho! 🎉", "Fechar");
                await Shell.Current.GoToAsync("..");
                return;
            }
            await IrParaAsync(_atual + 1);
        }

        private async Task IrParaAsync(int indice, bool animar = true)
        {
            if (_manual is null || indice < 0 || indice >= _paginas.Count) return;
            var avancar = indice > _atual;
            _atual = indice;

            if (animar)
                await Task.WhenAll(_conteudo.FadeToAsync(0, 110), _conteudo.TranslateToAsync(avancar ? -30 : 30, 0, 110));

            var (cap, pag, i) = _paginas[indice];
            var numCap = Array.IndexOf(_manual.Capitulos, cap) + 1;
            _conteudo.Clear();
            _conteudo.Add(new Label { Text = $"{cap.Emoji}  CAPÍTULO {numCap} · {cap.Titulo.ToUpperInvariant()}", FontSize = 12, CharacterSpacing = 1, TextColor = Ui.Verde, FontFamily = "OpenSansSemibold" });
            _conteudo.Add(new Label { Text = pag.Titulo, Style = Ui.Estilo("PageTitle"), FontSize = 26 });
            _conteudo.Add(new Label { Text = pag.Texto, FontSize = 17, LineHeight = 1.35 });

            if (pag.Pontos is { Length: > 0 } pontos)
            {
                var caixa = new VerticalStackLayout { Spacing = 6 };
                caixa.Add(new Label { Text = "💡 A reter", FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", FontSize = 15 });
                foreach (var ponto in pontos)
                    caixa.Add(new Label { Text = $"•  {ponto}", FontSize = 15 });
                _conteudo.Add(new Border { Padding = 16, Shadow = null, BackgroundColor = Ui.Cor("SoftLight", "SoftDark"), StrokeThickness = 0, Content = caixa });
            }

            if (pag.Exemplo is { } exemplo)
            {
                var caixa = new VerticalStackLayout { Spacing = 6 };
                caixa.Add(new Label { Text = pag.Codigo ? "⌨️ Exemplo de código" : "✏️ Exemplo", FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", FontSize = 15, TextColor = pag.Codigo ? Color.FromArgb("#D9C7EB") : null });
                caixa.Add(new Label
                {
                    Text = exemplo, FontSize = pag.Codigo ? 13 : 15, LineHeight = 1.25,
                    FontFamily = pag.Codigo ? (DeviceInfo.Platform == DevicePlatform.Android ? "monospace" : "Consolas") : null,
                    TextColor = pag.Codigo ? Color.FromArgb("#F1E9F8") : null
                });
                _conteudo.Add(new Border
                {
                    Padding = 16, Shadow = null, StrokeThickness = pag.Codigo ? 0 : 1,
                    BackgroundColor = pag.Codigo ? Color.FromArgb("#2A1F35") : Ui.Cor("White", "CardDark"),
                    Content = caixa
                });
            }

            _conteudo.Add(new Label { Text = "Desliza para mudar de página ⇆", Style = Ui.Estilo("Muted"), FontSize = 12, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 10, 0, 0) });

            _contador.Text = $"{indice + 1} / {_paginas.Count}";
            _anterior.IsEnabled = indice > 0;
            _anterior.Opacity = indice > 0 ? 1 : 0.4;
            _seguinte.Text = indice == _paginas.Count - 1 ? "Terminar ✓" : "Seguinte ›";
            ManuaisService.MarcarLida(_manual, i);
            _barra.Progress = (double)(indice + 1) / _paginas.Count;
            await _scroll.ScrollToAsync(0, 0, false);

            if (animar)
            {
                _conteudo.TranslationX = avancar ? 30 : -30;
                await Task.WhenAll(_conteudo.FadeToAsync(1, 160), _conteudo.TranslateToAsync(0, 0, 160, Easing.CubicOut));
            }
        }
    }
}
