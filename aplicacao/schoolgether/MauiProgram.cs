using Microsoft.Extensions.Logging;
using schoolgether.Pages;
using schoolgether.Services;

namespace schoolgether
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Merriweather-Bold.ttf", "MerriweatherBold");
                });

            builder.Services.AddSingleton<BibliotecaService>();
            builder.Services.AddTransient<BibliotecaPage>();
            builder.Services.AddTransient<PublicarLivroPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
