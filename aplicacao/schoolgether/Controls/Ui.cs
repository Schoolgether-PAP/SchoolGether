using Microsoft.Maui.Controls.Shapes;

namespace schoolgether.Controls
{
    /// <summary>Peças visuais com os estilos da app, para páginas feitas em C#.</summary>
    public static class Ui
    {
        public static Style Estilo(string nome) => (Style)Application.Current!.Resources[nome];

        public static Color Cor(string claro, string escuro) =>
            (Color)Application.Current!.Resources[Application.Current.RequestedTheme == AppTheme.Dark ? escuro : claro];

        public static Color Verde => Cor("Accent", "PrimaryDark");
        public static Color Vermelho => Cor("ErrorLight", "ErrorDark");

        public static Label Titulo(string texto) => Cabecalho(new() { Text = texto, Style = Estilo("PageTitle"), FontSize = 26 }, SemanticHeadingLevel.Level1);
        public static Label Subtitulo(string texto) => Cabecalho(new() { Text = texto, Style = Estilo("CardTitle") }, SemanticHeadingLevel.Level2);

        // leitores de ecrã (TalkBack, Narrador): os títulos são anunciados como cabeçalhos, para saltar entre secções
        private static Label Cabecalho(Label l, SemanticHeadingLevel nivel) { SemanticProperties.SetHeadingLevel(l, nivel); return l; }

        /// <summary>Texto para leitores de ecrã sem os emojis decorativos do início («📤 Exportar» → «Exportar»).</summary>
        public static string SemEmoji(string texto)
        {
            var i = 0;
            while (i < texto.Length && !char.IsLetterOrDigit(texto[i]) && texto[i] != '«' && texto[i] != '+') i++;
            return i < texto.Length ? texto[i..] : texto;
        }
        public static Label Texto(string texto, double tamanho = 15) => new() { Text = texto, FontSize = tamanho };
        public static Label Discreto(string texto) => new() { Text = texto, Style = Estilo("Muted") };

        public static Border Cartao(View conteudo) => new() { Padding = 20, Content = conteudo };

        public static Border Chip(string texto, Color? fundo = null)
        {
            var chip = new Border { Style = Estilo("Chip"), VerticalOptions = LayoutOptions.Center, Content = new Label { Text = texto, Style = Estilo("ChipText") } };
            if (fundo is not null) chip.BackgroundColor = fundo;
            return chip;
        }

        public static Button Botao(string texto, Func<Task> acao, bool contorno = false)
        {
            var b = new Button { Text = texto };
            SemanticProperties.SetDescription(b, SemEmoji(texto));
            if (contorno) b.StyleClass = new[] { "Contorno" };
            b.Clicked += async (_, _) => await acao();
            return b;
        }

        public static Border Campo(View entrada) => new()
        {
            Padding = new Thickness(12, 0),
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Stroke = Cor("CardLine", "Gray600"),
            BackgroundColor = Cor("White", "CardDark"),
            Shadow = null,
            Content = entrada
        };

        public static Label Rotulo(string texto) => new() { Text = texto, FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 6, 0, 0) };

        /// <summary>Número grande com legenda, para estatísticas.</summary>
        public static Border Numero(string valor, string legenda)
        {
            var b = NumeroBase(valor, legenda);
            SemanticProperties.SetDescription(b, $"{valor} {legenda}");
            return b;
        }

        private static Border NumeroBase(string valor, string legenda) => new()
        {
            Padding = new Thickness(16, 14),
            Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = valor, FontSize = 28, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold" },
                    new Label { Text = legenda, Style = Estilo("Muted"), FontSize = 13 }
                }
            }
        };

        public static Grid Linha(View esquerda, View direita)
        {
            var g = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 10 };
            g.Add(esquerda, 0);
            g.Add(direita, 1);
            return g;
        }

        public static ContentPage Pagina(string titulo, VerticalStackLayout raiz, ContentPage pagina)
        {
            pagina.Title = titulo;
            Shell.SetTabBarIsVisible(pagina, false);
            raiz.Padding = new Thickness(20, 24);
            raiz.Spacing = 14;
            pagina.Content = new ScrollView { Content = raiz };
            return pagina;
        }
    }
}
