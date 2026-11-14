using Microsoft.Extensions.Logging;
using GestaoComercialApp.Services;
using GestaoComercialApp.Views;

namespace GestaoComercialApp;

/// <summary>
/// Classe de inicialização e configuração de Injeção de Dependência do .NET MAUI.
/// </summary>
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
            });

        // Registra o serviço de Banco de Dados SQLite como Singleton (uma única instância no app)
        builder.Services.AddSingleton<DatabaseService>();

        // Registra as páginas da aplicação no container de Injeção de Dependência
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<ClientesPage>();
        builder.Services.AddTransient<ProdutosPage>();
        builder.Services.AddTransient<ComprasPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
