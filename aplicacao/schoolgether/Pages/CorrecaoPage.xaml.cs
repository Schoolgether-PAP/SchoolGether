using Microsoft.Maui.Controls.Shapes;
using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(TrabalhoId), "id")]
    public partial class CorrecaoPage : ContentPage
    {
        private bool _construido;

        public CorrecaoPage()
        {
            InitializeComponent();
        }

        public string TrabalhoId { get; set; } = string.Empty;

        private int Numero => int.TryParse(TrabalhoId, out var id) ? id : 0;

        private static Style Estilo(string nome) => (Style)Application.Current!.Resources[nome];

        private static Color Cor(string claro, string escuro) =>
            (Color)Application.Current!.Resources[Application.Current.RequestedTheme == AppTheme.Dark ? escuro : claro];

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_construido || TarefasService.SubmissaoDe(Numero) is not { } sub)
                return;
            _construido = true;

            var trabalho = EscolaService.Trabalhos.First(t => t.Id == Numero);
            var perguntas = TarefasService.Perguntas[Numero];
            var certas = TarefasService.Certas(sub);
            var nota = TarefasService.Nota(sub);

            CabecalhoLabel.Text = $"{trabalho.Disciplina} · enviado a {sub.Enviado.ToString("d 'de' MMMM, HH:mm", EscolaService.Pt)}";
            TituloLabel.Text = trabalho.Titulo;
            NotaLabel.Text = EscolaService.Formatar(nota);
            CertasLabel.Text = $"{certas} de {perguntas.Length} respostas certas";
            MensagemLabel.Text = nota >= 17 ? "Excelente trabalho! 🎉" : nota >= 14 ? "Bom trabalho, falta pouco para a perfeição." : nota >= 10 ? "Positivo! Revê os temas abaixo para subir a nota." : "Ainda não chegou lá. Os exemplos abaixo vão ajudar.";

            // comentário do professor e ligação para tirar dúvidas
            if (ProfessorService.Comentario(Numero, AlunoService.Nome) is { } comentario)
                Raiz.Insert(3, schoolgether.Controls.Ui.Cartao(new Label { Text = $"💬 O professor comentou:\n«{comentario}»", FontSize = 15 }));
            var id = Numero;
            Raiz.Add(schoolgether.Controls.Ui.Botao("❓ Perguntar ao professor sobre este trabalho", () => Shell.Current.GoToAsync($"Duvidas?trabalho={id}"), contorno: true));

            // estatísticas por tema (do mais fraco para o mais forte)
            var temas = TarefasService.PorTema(sub);
            foreach (var t in temas)
            {
                var barra = new ProgressBar { Progress = 0, ProgressColor = t.Percentagem >= 0.75 ? Cor("Accent", "PrimaryDark") : Cor("ErrorLight", "ErrorDark") };
                TemasLista.Add(new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Grid
                        {
                            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                            Children = { new Label { Text = t.Tema, FontSize = 15 } }
                        }.Also(g => g.Add(new Label { Text = $"{t.Certas}/{t.Total} · {t.Percentagem:P0}", FontFamily = "OpenSansSemibold" }, 1, 0)),
                        barra
                    }
                });
                _ = barra.ProgressTo(t.Percentagem, 700, Easing.CubicOut);
            }

            // onde melhorar: temas com erros, com dica, exemplo e como não voltar a errar
            var fracos = temas.Where(t => t.Certas < t.Total).ToList();
            if (fracos.Count == 0)
            {
                MelhorarLista.Add(new Label { Text = "Acertaste em todos os temas. Continua assim! 💪", FontSize = 15 });
            }
            foreach (var t in fracos)
            {
                var dica = TarefasService.Dicas.FirstOrDefault(d => d.Tema == t.Tema);
                if (dica is null)
                {
                    // temas criados pelo professor ainda não têm exemplo próprio
                    MelhorarLista.Add(new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            new Label { Text = $"{t.Tema} · {t.Total - t.Certas} {(t.Total - t.Certas == 1 ? "erro" : "erros")}", Style = Estilo("CardTitle"), FontSize = 16, TextColor = Cor("ErrorLight", "ErrorDark") },
                            new Label { Text = "Lê a explicação de cada pergunta errada na correção abaixo e tenta refazê-la sem olhar para a resposta. Se a dúvida continuar, usa «Perguntar ao professor» no fim desta página.", FontSize = 15 }
                        }
                    });
                    continue;
                }

                var exemplo = new Border
                {
                    IsVisible = false,
                    Padding = 14,
                    BackgroundColor = Cor("Secondary", "SoftDark"),
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 10 },
                    Content = new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            new Label { Text = "Exemplo resolvido", FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold },
                            new Label { Text = dica.Exemplo, FontFamily = "monospace", FontSize = 14 },
                            new Label { Text = "Para não voltar a errar", FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 6, 0, 0) },
                            new Label { Text = dica.NaoErrar, FontSize = 14 }
                        }
                    }
                };
                var botao = new Button { Text = "Ver exemplo de como melhorar", StyleClass = new[] { "Contorno" } };
                botao.Clicked += async (_, _) =>
                {
                    exemplo.IsVisible = !exemplo.IsVisible;
                    botao.Text = exemplo.IsVisible ? "Esconder exemplo" : "Ver exemplo de como melhorar";
                    if (exemplo.IsVisible) { exemplo.Opacity = 0; await exemplo.FadeToAsync(1, 250); }
                };

                MelhorarLista.Add(new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label { Text = $"{t.Tema} · {t.Total - t.Certas} {(t.Total - t.Certas == 1 ? "erro" : "erros")}", Style = Estilo("CardTitle"), FontSize = 16, TextColor = Cor("ErrorLight", "ErrorDark") },
                        new Label { Text = dica.ComoMelhorar, FontSize = 15 },
                        botao,
                        exemplo
                    }
                });
            }

            // correção pergunta a pergunta
            for (var i = 0; i < perguntas.Length; i++)
            {
                var p = perguntas[i];
                var resposta = i < sub.Respostas.Length ? sub.Respostas[i] : -1;
                var certa = resposta == p.Correta;
                var conteudo = new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        new Label { Text = $"{(certa ? "✓ Certa" : "✗ Errada")} · Pergunta {i + 1} · {p.Tema}", FontFamily = "OpenSansSemibold", FontAttributes = FontAttributes.Bold, TextColor = certa ? Cor("Accent", "PrimaryDark") : Cor("ErrorLight", "ErrorDark") },
                        new Label { Text = p.Enunciado, Style = Estilo("CardTitle"), FontSize = 15 },
                        new Label { Text = $"A tua resposta: {(resposta >= 0 ? p.Opcoes[resposta] : "sem resposta")}", FontSize = 14 }
                    }
                };
                if (!certa)
                    conteudo.Add(new Label { Text = $"Resposta certa: {p.Opcoes[p.Correta]}", FontSize = 14, FontFamily = "OpenSansSemibold" });
                conteudo.Add(new Label { Text = p.Explicacao, Style = Estilo("Muted") });
                PerguntasLista.Add(new Border { Padding = 20, Content = conteudo });
            }

            _ = Animacoes.EntrarAsync(Raiz);
        }
    }

    internal static class ObjetoExtensoes
    {
        public static T Also<T>(this T objeto, Action<T> acao) { acao(objeto); return objeto; }
    }
}
