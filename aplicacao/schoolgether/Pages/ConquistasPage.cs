using Microsoft.Maui.Controls.Shapes;
using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Aluno: pontos, nível, sequência de dias e medalhas.</summary>
    public class ConquistasPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public ConquistasPage() => Ui.Pagina("Conquistas", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private void Construir()
        {
            _raiz.Clear();
            var pontos = ConquistasService.Pontos;
            var nivel = ConquistasService.NivelDe(pontos);
            var seq = ConquistasService.SequenciaAtual;
            var medalhas = ConquistasService.Medalhas();

            _raiz.Add(Ui.Titulo("Conquistas"));

            // cartão do nível com degradê
            var pontosLabel = new Label { Text = "0", FontSize = 44, FontAttributes = FontAttributes.Bold, FontFamily = "OpenSansSemibold", TextColor = Ui.Cor("Heading", "TextDark") };
            var barra = new ProgressBar { Progress = 0, ProgressColor = Ui.Cor("Heading", "TextDark") };
            _raiz.Add(new Border
            {
                Padding = 22,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                Background = new LinearGradientBrush(new GradientStopCollection { new(Ui.Verde, 0f), new(Ui.Cor("Secondary", "SoftDark"), 1f) }, new Point(0, 0), new Point(1, 1)),
                Content = new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        new Label { Text = $"NÍVEL {nivel.Numero} · {nivel.Nome.ToUpperInvariant()}", FontSize = 13, CharacterSpacing = 1.5, FontFamily = "OpenSansSemibold", TextColor = Ui.Cor("Heading", "TextDark") },
                        new HorizontalStackLayout { Spacing = 6, Children = { pontosLabel, new Label { Text = "pontos", FontSize = 16, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, 0, 10), TextColor = Ui.Cor("Heading", "TextDark") } } },
                        barra,
                        new Label { Text = nivel.Numero >= 8 ? "Chegaste ao nível máximo! 👑" : $"Faltam {nivel.PontosFim - pontos} pontos para o nível {nivel.Numero + 1}", FontSize = 14, TextColor = Ui.Cor("Heading", "TextDark") }
                    }
                }
            });
            Animacoes.Contar(pontosLabel, pontos);
            _ = barra.ProgressTo(Math.Clamp((double)(pontos - nivel.PontosInicio) / (nivel.PontosFim - nivel.PontosInicio), 0, 1), 900, Easing.CubicOut);

            // sequência: últimos 7 dias
            var dias = ConquistasService.DiasAtivos.ToHashSet();
            var semana = new Grid { ColumnSpacing = 6 };
            for (var i = 6; i >= 0; i--)
            {
                var d = DateTime.Today.AddDays(-i);
                var ativo = dias.Contains(d.ToString("yyyy-MM-dd"));
                semana.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                semana.Add(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Border
                        {
                            WidthRequest = 36, HeightRequest = 36, StrokeThickness = 0, HorizontalOptions = LayoutOptions.Center,
                            StrokeShape = new RoundRectangle { CornerRadius = 18 },
                            BackgroundColor = ativo ? Color.FromArgb("#FF7043") : Ui.Cor("Gray100", "SoftDark"),
                            Content = new Label { Text = ativo ? "🔥" : "", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
                        },
                        new Label { Text = d.ToString("ddd", EscolaService.Pt)[..3], FontSize = 11, HorizontalOptions = LayoutOptions.Center, Style = Ui.Estilo("Muted") }
                    }
                }, 6 - i, 0);
            }
            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    Ui.Linha(Ui.Subtitulo($"🔥 {seq} {(seq == 1 ? "dia seguido" : "dias seguidos")}"), Ui.Chip($"recorde: {ConquistasService.MelhorSequencia}")),
                    Ui.Discreto(seq == 0 ? "Abre a app hoje para começar uma sequência." : "Volta amanhã para não perder a sequência!"),
                    semana
                }
            }));

            // medalhas em grelha
            var ganhas = medalhas.Count(m => m.Ganha);
            var grelha = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 10, RowSpacing = 10 };
            for (var i = 0; i < medalhas.Count; i++)
            {
                var m = medalhas[i];
                if (i % 2 == 0) grelha.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var emoji = new Label { Text = m.Emoji, FontSize = 34, HorizontalOptions = LayoutOptions.Center, Opacity = m.Ganha ? 1 : 0.3 };
                var cartao = new Border
                {
                    Padding = 14,
                    BackgroundColor = m.Ganha ? Ui.Verde.WithAlpha(0.15f) : Colors.Transparent,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 4,
                        Children =
                        {
                            emoji,
                            new Label { Text = m.Nome, FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center },
                            new Label { Text = m.Descricao, FontSize = 12, HorizontalTextAlignment = TextAlignment.Center, Style = Ui.Estilo("Muted") },
                            new Label { Text = m.Ganha ? "✓ Ganha" : m.Progresso, FontSize = 12, FontFamily = "OpenSansSemibold", HorizontalTextAlignment = TextAlignment.Center, TextColor = m.Ganha ? Ui.Verde : Ui.Cor("Gray500", "Gray300") }
                        }
                    }
                };
                var med = m;
                cartao.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                    {
                        await emoji.RotateToAsync(emoji.Rotation + 360, 500, Easing.CubicOut);
                        if (med.Ganha)
                            await DisplayAlertAsync($"{med.Emoji} {med.Nome}", $"{med.Descricao}.\n\nCredencial: {ConquistasService.CodigoCredencial(AuthService.Aluno.Nome, med.Id)}\nAparece no teu portefólio.", "OK");
                    })
                });
                grelha.Add(cartao, i % 2, i / 2);
            }
            _raiz.Add(Ui.Linha(Ui.Subtitulo("Medalhas"), Ui.Chip($"{ganhas}/{medalhas.Count}")));
            _raiz.Add(grelha);

            // de onde vêm os pontos
            var origem = new VerticalStackLayout { Spacing = 8, Children = { Ui.Subtitulo("De onde vêm os teus pontos") } };
            foreach (var (motivo, p) in ConquistasService.Pontuacao().OrderByDescending(x => x.Pontos))
                origem.Add(Ui.Linha(Ui.Texto(motivo, 14), new Label { Text = $"+{p}", FontFamily = "OpenSansSemibold", TextColor = Ui.Verde }));
            if (origem.Children.Count == 1) origem.Add(Ui.Discreto("Entrega trabalhos, lê materiais e avalia-os para ganhar pontos."));
            _raiz.Add(Ui.Cartao(origem));

            _raiz.Add(Ui.Botao("🎓 Abrir o meu portefólio", () => Shell.Current.GoToAsync("Portefolio"), contorno: true));
        }
    }

    /// <summary>Aluno: portefólio com trabalhos avaliados e credenciais verificáveis (medalhas).</summary>
    public class PortefolioPage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();

        public PortefolioPage() => Ui.Pagina("Portefólio", _raiz, this);

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Construir();
            _ = Animacoes.EntrarAsync(_raiz);
        }

        private static List<(string Titulo, string Disciplina, double Nota, DateTime Data, string Id)> Trabalhos()
        {
            var lista = new List<(string, string, double, DateTime, string)>();
            foreach (var t in EscolaService.TrabalhosDoAluno)
            {
                var sub = TarefasService.SubmissaoDe(t.Id);
                var nota = sub is not null ? TarefasService.Nota(sub) : ProfessorService.NotaManual(t.Id, AuthService.Aluno.Nome);
                if (nota is { } n) lista.Add((t.Titulo, t.Disciplina, n, sub?.Enviado ?? t.Entrega ?? DateTime.Today, $"trabalho{t.Id}"));
            }
            return lista.OrderByDescending(x => x.Item3).ToList();
        }

        private void Construir()
        {
            _raiz.Clear();
            var aluno = AuthService.Aluno.Nome;
            var trabalhos = Trabalhos();
            var medalhas = ConquistasService.Medalhas().Where(m => m.Ganha).ToList();
            var nivel = ConquistasService.NivelAtual;

            _raiz.Add(Ui.Titulo("O meu portefólio"));
            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    Ui.Subtitulo(aluno),
                    Ui.Discreto($"Turma A · {EscolaService.Instituicao} · {EscolaService.AnoLetivoAtual}"),
                    Ui.Texto($"Nível {nivel.Numero} ({nivel.Nome}) · {medalhas.Count} credenciais · {trabalhos.Count} trabalhos avaliados", 14)
                }
            }));

            // credenciais
            var cred = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Credenciais") } };
            if (medalhas.Count == 0) cred.Add(Ui.Discreto("Ganha medalhas para teres credenciais no portefólio."));
            foreach (var m in medalhas)
            {
                var codigo = ConquistasService.CodigoCredencial(aluno, m.Id);
                cred.Add(Ui.Linha(
                    new VerticalStackLayout { Children = { Ui.Texto($"{m.Emoji} {m.Nome}", 15), new Label { Text = codigo, FontSize = 12, FontFamily = "monospace", Style = Ui.Estilo("Muted") } } },
                    Ui.Chip("✓ verificada")));
            }
            _raiz.Add(Ui.Cartao(cred));

            // trabalhos em destaque
            var lista = new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Trabalhos avaliados") } };
            if (trabalhos.Count == 0) lista.Add(Ui.Discreto("Ainda não tens trabalhos com nota."));
            foreach (var t in trabalhos)
                lista.Add(Ui.Linha(
                    new VerticalStackLayout { Children = { Ui.Texto(t.Titulo, 15), Ui.Discreto($"{t.Disciplina} · {t.Data:dd/MM/yyyy}") } },
                    Ui.Chip(EscolaService.Formatar(t.Nota), t.Nota >= 17 ? Ui.Verde.WithAlpha(0.3f) : null)));
            _raiz.Add(Ui.Cartao(lista));

            // competências principais
            var fortes = ConquistasService.Competencias().Where(c => c.Dominio >= 0.65).Take(5).ToList();
            if (fortes.Count > 0)
            {
                var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
                foreach (var c in fortes) flex.Add(Ui.Chip(c.Nome).Also(ch => ch.Margin = new Thickness(0, 0, 8, 8)));
                _raiz.Add(Ui.Cartao(new VerticalStackLayout { Spacing = 10, Children = { Ui.Subtitulo("Pontos fortes"), flex } }));
            }

            _raiz.Add(Ui.Botao("📤 Partilhar portefólio", async () =>
            {
                var texto = $"Portefólio de {aluno} — {EscolaService.Instituicao}\n" +
                            $"Nível {nivel.Numero} ({nivel.Nome})\n\nCredenciais:\n" +
                            string.Join("\n", medalhas.Select(m => $"• {m.Nome} — {ConquistasService.CodigoCredencial(aluno, m.Id)}")) +
                            "\n\nTrabalhos:\n" + string.Join("\n", trabalhos.Select(t => $"• {t.Titulo} ({t.Disciplina}): {EscolaService.Formatar(t.Nota)}")) +
                            "\n\nGerado pela SchoolGether.";
                await Share.Default.RequestAsync(new ShareTextRequest { Title = "O meu portefólio", Text = texto });
            }));
            _raiz.Add(Ui.Discreto("Os códigos das credenciais permitem à escola confirmar que a conquista é tua."));
        }
    }
}
