using schoolgether.Services;

namespace schoolgether.Pages
{
    // Animação de entrada: o sagui aparece, o nome aparece, o sagui pisca o olho e tudo desaparece.
    // Depois segue para o login, ou diretamente para a área do utilizador se a sessão já existir.
    public partial class IntroPage : ContentPage
    {
        private bool _feito;

        public IntroPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_feito)
                return;
            _feito = true;

            await Task.WhenAll(Mascote.FadeToAsync(1, 600, Easing.CubicOut), Mascote.ScaleToAsync(1, 600, Easing.CubicOut));
            await Task.WhenAll(NomeLabel.FadeToAsync(1, 500), NomeLabel.TranslateToAsync(0, 0, 500, Easing.CubicOut));
            await LemaLabel.FadeToAsync(1, 350);

            // piscar o olho
            await Task.Delay(250);
            MascotePisca.Opacity = 1;
            Mascote.Opacity = 0;
            await Task.Delay(260);
            Mascote.Opacity = 1;
            MascotePisca.Opacity = 0;
            await Task.Delay(500);

            await Conteudo.FadeToAsync(0, 450, Easing.CubicIn);

            var conta = SessionService.Current;
            if (conta is null) await Shell.Current.GoToAsync("//Login", false);
            else await AppShell.EntrarAsync(conta.Role, false);
        }
    }
}
