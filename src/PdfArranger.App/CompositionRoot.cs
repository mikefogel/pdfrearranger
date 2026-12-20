using Microsoft.Extensions.DependencyInjection;
using PdfArranger.App.ViewModels;
using PdfArranger.Core;

namespace PdfArranger.App;

/// <summary>Einziger Ort, an dem die Abhängigkeiten zusammengesetzt werden.</summary>
public static class CompositionRoot
{
    public static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddPdfArrangerCore();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }
}
