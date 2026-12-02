using schoolgether.Controls;
using schoolgether.Services;

namespace schoolgether.Pages
{
    /// <summary>Aluno: materiais guardados para ler sem internet (cifrados, só abrem na app).</summary>
    public class OfflinePage : ContentPage
    {
        private readonly VerticalStackLayout _raiz = new();
        private readonly VerticalStackLayout _lista = new() { Spacing = 12 };

        public OfflinePage()
        {
            Ui.Pagina("Leitura offline", _raiz, this);
            _raiz.Add(Ui.Titulo("Leitura offline"));
            _raiz.Add(Ui.Cartao(new VerticalStackLayout
            {
                Spacing = 6,
                Children =
                {
                    Ui.Subtitulo("🔒 Protegido"),
                    Ui.Texto("Os materiais ficam cifrados no telemóvel e só abrem aqui na app. Não é possível copiar o texto nem tirar capturas de ecrã no leitor.", 14),
                    Ui.Discreto($"Cada cópia dura {OfflineService.DiasValidade} dias; depois renova-a com internet.")
                }
            }));
            _raiz.Add(_lista);
            _raiz.Add(Ui.Discreto("Para guardar um material, abre-o em Materiais e toca em \"Guardar para ler offline\"."));
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Mostrar();
            _ = Animacoes.EntrarAsync(_lista);
        }

        private void Mostrar()
        {
            _lista.Clear();
            var copias = OfflineService.Copias.OrderByDescending(c => c.GuardadoEm).ToList();
            if (copias.Count == 0)
                _lista.Add(Ui.Cartao(new VerticalStackLayout { Spacing = 4, Children = { Ui.Texto("📭 Ainda não tens materiais offline."), Ui.Discreto("Guarda-os antes de ficares sem internet.") } }));

            foreach (var c in copias)
            {
                var id = c.MaterialId;
                var dias = Math.Max(0, (int)Math.Ceiling((c.ExpiraEm - DateTime.Now).TotalDays));
                var estado = c.Expirada ? Ui.Chip("Expirou", Ui.Vermelho.WithAlpha(0.25f)) : Ui.Chip(dias <= 5 ? $"expira em {dias} d" : "✓ disponível", dias <= 5 ? Color.FromArgb("#FFC107").WithAlpha(0.3f) : null);

                var acoes = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 8 };
                acoes.Add(c.Expirada
                    ? Ui.Botao("Renovar", async () => { OfflineService.Renovar(id); await DisplayAlertAsync("Renovado", $"Disponível mais {OfflineService.DiasValidade} dias.", "OK"); Mostrar(); })
                    : Ui.Botao("📖 Ler", () => Shell.Current.GoToAsync($"Leitor?id={id}")), 0);
                acoes.Add(Ui.Botao("Remover", async () =>
                {
                    if (!await DisplayAlertAsync("Remover", $"Apagar \"{c.Titulo}\" deste telemóvel?", "Remover", "Cancelar")) return;
                    OfflineService.Remover(id);
                    Mostrar();
                }, contorno: true), 1);

                _lista.Add(Ui.Cartao(new VerticalStackLayout
                {
                    Spacing = 8,
                    Children =
                    {
                        Ui.Linha(Ui.Discreto(c.Disciplina), estado),
                        Ui.Subtitulo(c.Titulo),
                        Ui.Discreto($"Guardado a {c.GuardadoEm:dd/MM} · lido {c.Leituras} {(c.Leituras == 1 ? "vez" : "vezes")}"),
                        acoes
                    }
                }));
            }
        }
    }

    /// <summary>Leitor protegido: decifra só em memória, bloqueia capturas de ecrã e mostra marca de água com o nome.</summary>
    [QueryProperty(nameof(MaterialId), "id")]
    public class LeitorPage : ContentPage
    {
        private readonly Label _texto = new() { FontSize = 18, LineHeight = 1.4 };
        private readonly Grid _marca = new() { InputTransparent = true };

        public string MaterialId { get; set; } = string.Empty;

        public LeitorPage()
        {
            Title = "Leitor";
            Shell.SetTabBarIsVisible(this, false);

            var tamanho = new Slider(14, 26, 18) { MinimumTrackColor = Ui.Verde };
            tamanho.ValueChanged += (_, e) => _texto.FontSize = e.NewValue;
            var topo = new Grid { ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 10, Padding = new Thickness(20, 8) };
            topo.Add(new Label { Text = "A", FontSize = 14, VerticalOptions = LayoutOptions.Center }, 0);
            topo.Add(tamanho, 1);
            topo.Add(new Label { Text = "A", FontSize = 24, VerticalOptions = LayoutOptions.Center }, 2);

            var conteudo = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
            conteudo.Add(topo, 0, 0);
            var area = new Grid();
            area.Add(new ScrollView { Content = new VerticalStackLayout { Padding = new Thickness(24, 12, 24, 40), Children = { new Label { Text = "🔒 Leitura protegida", Style = Ui.Estilo("Muted"), FontSize = 12 }, _texto } } });
            area.Add(_marca);
            conteudo.Add(area, 0, 1);
            Content = conteudo;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            EcraProtegido.Ativar(true);

            // marca de água discreta com o nome de quem lê (desencoraja fotografias ao ecrã)
            _marca.Clear();
            var nome = SessionService.Current?.Nome ?? "SchoolGether";
            for (var i = 0; i < 6; i++)
                _marca.Add(new Label { Text = $"{nome} · {DateTime.Today:dd/MM/yyyy}", Rotation = -25, Opacity = 0.07, FontSize = 22, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 60 + i * 130, 0, 0) });

            var texto = int.TryParse(MaterialId, out var id) ? await OfflineService.AbrirAsync(id) : null;
            if (texto is null)
            {
                await DisplayAlertAsync("Não é possível abrir", "A cópia expirou ou foi alterada fora da app. Volta a guardá-la.", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }
            _texto.Text = texto;
            _texto.Opacity = 0;
            await _texto.FadeToAsync(1, 300);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            EcraProtegido.Ativar(false);
            _texto.Text = string.Empty; // não deixa o texto decifrado em memória no ecrã
        }
    }
}
