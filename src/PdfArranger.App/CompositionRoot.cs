using Microsoft.Extensions.DependencyInjection;
using PdfArranger.App.ViewModels;
using PdfArranger.App.Dienste;
using PdfArranger.Core;
using PdfArranger.Core.Dienste;
using PdfArranger.Pdf;

namespace PdfArranger.App;

/// <summary>Einziger Ort, an dem die Abhängigkeiten zusammengesetzt werden.</summary>
public static class CompositionRoot
{
    public static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddPdfArrangerCore();
        services.AddPdfArrangerPdf();
        services.AddSingleton<UiMeldungsDienst>();
        services.AddSingleton<IMeldungsDienst>(sp => sp.GetRequiredService<UiMeldungsDienst>());
        services.AddSingleton<IStatuszeile>(sp => sp.GetRequiredService<UiMeldungsDienst>());
        services.AddSingleton<ILadedienst, Ladedienst>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }
}
