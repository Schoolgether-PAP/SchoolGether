namespace schoolgether.Services
{
    /// <summary>
    /// Impede capturas e gravações de ecrã enquanto o leitor protegido está aberto.
    /// Android: FLAG_SECURE. Windows: o ecrã aparece preto em capturas (WDA_EXCLUDEFROMCAPTURE).
    /// </summary>
    public static partial class EcraProtegido
    {
#if WINDOWS
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(nint hWnd, uint dwAffinity);
#endif

        public static void Ativar(bool ligado)
        {
            try
            {
#if ANDROID
                var janela = Platform.CurrentActivity?.Window;
                if (ligado) janela?.AddFlags(Android.Views.WindowManagerFlags.Secure);
                else janela?.ClearFlags(Android.Views.WindowManagerFlags.Secure);
#elif WINDOWS
                if (Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is Microsoft.UI.Xaml.Window janela)
                    SetWindowDisplayAffinity(WinRT.Interop.WindowNative.GetWindowHandle(janela), ligado ? 0x11u : 0u);
#endif
            }
            catch (Exception e)
            {
                LogService.Aviso("Leitor", $"Proteção de ecrã indisponível: {e.GetType().Name}");
            }
        }
    }
}
