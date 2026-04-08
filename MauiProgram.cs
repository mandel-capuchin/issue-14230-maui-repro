using Esri.ArcGISRuntime.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Hosting;

namespace Issue14230Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseArcGISRuntime()
            .ConfigureFonts(fonts =>
            {
                // No custom fonts needed for the repro app.
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
