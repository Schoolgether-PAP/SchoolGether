using schoolgether.Services;

namespace schoolgether.Pages
{
    [QueryProperty(nameof(TrabalhoId), "id")]
    public partial class FazerTrabalhoPage : ContentPage
    {
        private int[] _respostas = Array.Empty<int>();
        private bool _construido;

        public FazerTrabalhoPage()
        {
            InitializeComponent();
        }

        public string TrabalhoId { get; set; } = string.Empty;

        private int Numero => int.TryParse(TrabalhoId, out var id) ? id : 0;

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_construido || !TarefasService.Perguntas.TryGetValue(Numero, out var perguntas))
                return;
            _construido = true;

            var trabalho = EscolaService.Trabalhos.First(t => t.Id == Numero);
            TituloLabel.Text = $"{trabalho.Disciplina} · {trabalho.Titulo}";
            _respostas = Enumerable.Repeat(-1, perguntas.Length).ToArray();

            var muted = (Style)Application.Current!.Resources["Muted"];
            var titulo = (Style)Application.Current.Resources["CardTitle"];
            for (var i = 0; i < perguntas.Length; i++)
            {
                var indice = i;
                var p = perguntas[i];
                var opcoes = new VerticalStackLayout { Spacing = 2 };
                for (var o = 0; o < p.Opcoes.Length; o++)
                {
                    var opcao = o;
                    var radio = new RadioButton { Content = p.Opcoes[o], GroupName = $"p{i}" };
                    radio.CheckedChanged += (_, e) => { if (e.Value) { _respostas[indice] = opcao; Atualizar(); } };
                    opcoes.Add(radio);
                }

                PerguntasLista.Add(new Border
                {
                    Padding = 20,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            new Label { Text = $"Pergunta {i + 1} · {p.Tema}", Style = muted, FontSize = 13 },
                            new Label { Text = p.Enunciado, Style = titulo, FontSize = 16 },
                            opcoes
                        }
                    }
                });
            }

            Atualizar();
            _ = Animacoes.EntrarAsync(PerguntasLista);
        }

        private void Atualizar()
        {
            var feitas = _respostas.Count(r => r >= 0);
            ProgressoLabel.Text = $"{feitas} de {_respostas.Length} respondidas";
            _ = Barra.ProgressTo(_respostas.Length == 0 ? 0 : (double)feitas / _respostas.Length, 250, Easing.CubicOut);
        }

        private async void OnEnviarClicked(object? sender, EventArgs e)
        {
            var faltam = _respostas.Count(r => r < 0);
            if (faltam > 0)
            {
                await DisplayAlertAsync("Faltam respostas", $"Ainda tens {faltam} {(faltam == 1 ? "pergunta" : "perguntas")} por responder.", "Continuar");
                return;
            }

            if (!await DisplayAlertAsync("Enviar trabalho", "Depois de enviar já não podes mudar as respostas. Enviar agora?", "Enviar", "Rever"))
                return;

            TarefasService.Enviar(Numero, _respostas);
            await Shell.Current.GoToAsync($"../Correcao?id={Numero}");
        }
    }
}
