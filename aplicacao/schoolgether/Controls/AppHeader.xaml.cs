using schoolgether.Services;

namespace schoolgether.Controls
{
    public partial class AppHeader : ContentView
    {
        public AppHeader()
        {
            InitializeComponent();
            Atualizar();
            PerfilService.Mudou += () => MainThread.BeginInvokeOnMainThread(Atualizar);
        }

        public void Atualizar()
        {
            var conta = SessionService.Current;
            InicialLabel.Text = conta?.Inicial ?? "?";
            var foto = PerfilService.FotoSource;
            FotoImagem.Source = foto;
            FotoImagem.IsVisible = foto is not null;
            EstadoPonto.Fill = new SolidColorBrush(Color.FromArgb(PerfilService.EstadoAtual.Cor));
            EstadoPonto.IsVisible = conta is not null;
            var primeiro = conta?.Nome.Split(' ').FirstOrDefault() ?? string.Empty;
            var ola = DateTime.Now.Hour switch { < 12 => "Bom dia", < 20 => "Boa tarde", _ => "Boa noite" };
            var emoji = DateTime.Now switch
            {
                { Month: 12 } => "🎄",
                { Month: 10, Day: >= 25 } => "🎃",
                { Month: 6 or 7 or 8 } => "☀️",
                { Month: 2, Day: 14 } => "💚",
                _ => "👋"
            };
            SaudacaoLabel.Text = primeiro.Length > 0 ? $"{ola}, {primeiro} {emoji}" : ola;
        }

        private static readonly string[] Frases =
        {
            "Vais arrasar hoje! 💪", "Uma pausa também conta 🍵", "Bora lá estudar? 📚",
            "Estou orgulhoso de ti 🌱", "Passo a passo chega-se longe 🚶", "Bebe água! 💧", "És incrível ✨"
        };

        private bool _aFalar;

        private async void OnMascoteTapped(object? sender, TappedEventArgs e)
        {
            if (_aFalar) return;
            _aFalar = true;
            var antes = SaudacaoLabel.Text;
            // Pulinho com rodopio
            await Mascote.TranslateToAsync(0, -8, 120, Easing.CubicOut);
            await Task.WhenAll(Mascote.RotateToAsync(360, 350, Easing.CubicInOut), Mascote.TranslateToAsync(0, 0, 350, Easing.BounceOut));
            Mascote.Rotation = 0;
            await SaudacaoLabel.FadeToAsync(0, 120);
            SaudacaoLabel.Text = Frases[Random.Shared.Next(Frases.Length)];
            await SaudacaoLabel.FadeToAsync(1, 160);
            await Task.Delay(2600);
            await SaudacaoLabel.FadeToAsync(0, 120);
            SaudacaoLabel.Text = antes;
            await SaudacaoLabel.FadeToAsync(1, 160);
            _aFalar = false;
        }

        private async void OnAvatarTapped(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync(AppShell.RotaPerfil);

        private async void OnMenuTapped(object? sender, TappedEventArgs e)
        {
            if (sender is VisualElement toque) await Animacoes.ToqueAsync(toque);
            await Shell.Current.Navigation.PushModalAsync(new MenuPage(), false);
        }
    }
}
