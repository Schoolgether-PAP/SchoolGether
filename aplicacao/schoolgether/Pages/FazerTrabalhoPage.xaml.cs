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
            var rascunho = AlunoService.Rascunho(Numero);
            var radios = new List<RadioButton[]>();

            var muted = (Style)Application.Current!.Resources["Muted"];
            var titulo = (Style)Application.Current.Resources["CardTitle"];
            for (var i = 0; i < perguntas.Length; i++)
            {
                var indice = i;
                var p = perguntas[i];
                var opcoes = new VerticalStackLayout { Spacing = 2 };
                var grupo = new RadioButton[p.Opcoes.Length];
                for (var o = 0; o < p.Opcoes.Length; o++)
                {
                    var opcao = o;
                    var radio = new RadioButton { Content = p.Opcoes[o], GroupName = $"p{i}" };
                    radio.CheckedChanged += (_, e) => { if (e.Value) { _respostas[indice] = opcao; AlunoService.GuardarRascunho(Numero, _respostas); Atualizar(); } };
                    grupo[o] = radio;
                    opcoes.Add(radio);
                }
                radios.Add(grupo);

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

            // retoma as respostas guardadas da última vez
            if (rascunho is not null && rascunho.Length == perguntas.Length)
            {
                for (var i = 0; i < rascunho.Length; i++)
                    if (rascunho[i] >= 0 && rascunho[i] < radios[i].Length) radios[i][rascunho[i]].IsChecked = true;
            }

            Atualizar();
            _ = Animacoes.EntrarAsync(PerguntasLista);
        }

        private void Atualizar()
        {
            var feitas = _respostas.Count(r => r >= 0);
            ProgressoLabel.Text = $"{feitas} de {_respostas.Length} respondidas" + (feitas > 0 ? " · guardado automaticamente" : "");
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
            AlunoService.ApagarRascunho(Numero);
            LembretesService.Agendar();
            await Shell.Current.GoToAsync($"../Correcao?id={Numero}");
        }
    }
}
