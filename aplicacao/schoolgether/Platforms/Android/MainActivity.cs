using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using AndroidX.Core.View;

namespace schoolgether
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        // A Shell repõe os ícones da barra de estado em branco; no tema claro ficam invisíveis.
        // Aqui escolhem-se ícones escuros no tema claro e claros no tema escuro.
        public void AjustarBarraDeEstado()
        {
            if (Window is not { } janela) return;
            var escuro = (Resources?.Configuration?.UiMode & UiMode.NightMask) == UiMode.NightYes;
            WindowCompat.GetInsetsController(janela, janela.DecorView).AppearanceLightStatusBars = !escuro;
        }

        public override void OnWindowFocusChanged(bool hasFocus)
        {
            base.OnWindowFocusChanged(hasFocus);
            if (hasFocus) AjustarBarraDeEstado();
        }

        public override void OnConfigurationChanged(Configuration newConfig)
        {
            base.OnConfigurationChanged(newConfig);
            AjustarBarraDeEstado();
        }
    }
}
