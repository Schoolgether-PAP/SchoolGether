using Microsoft.Extensions.DependencyInjection;
using schoolgether.Services;
namespace schoolgether
{
    public partial class App : Application

    {
        public App()
        {
            InitializeComponent();
            ThemeService.ApplySaved();

            // erros não tratados vão para os registos técnicos que o suporte consulta
            AppDomain.CurrentDomain.UnhandledException += (_, e) => LogService.Erro("App", (e.ExceptionObject as Exception)?.GetType().Name + ": " + (e.ExceptionObject as Exception)?.Message);
            TaskScheduler.UnobservedTaskException += (_, e) => { LogService.Erro("Tarefa", $"{e.Exception.InnerException?.GetType().Name}: {e.Exception.InnerException?.Message}"); e.SetObserved(); };
            LogService.Info("App", $"Arranque · {LogService.Dispositivo}");
            ConquistasService.RegistarDiaAtivo();
            _ = Task.Run(() =>
            {
                try { Cofre.MigrarDadosAntigos(); }
                catch (Exception e) { LogService.Aviso("Cofre", $"Migração falhou: {e.GetType().Name}"); }
            });
            if (ApiService.Ligado) _ = ApiService.AtualizarContaAsync();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
