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
        services.AddSingleton<FensterProvider>();
        services.AddSingleton<IFensterProvider>(sp => sp.GetRequiredService<FensterProvider>());
        services.AddSingleton<IDateiDialogDienst, AvaloniaDateiDialogDienst>();
        services.AddSingleton<ISpeicherDienst, Speicherdienst>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<HauptansichtViewModel>(sp =>
        {
            var haupt = sp.GetRequiredService<MainWindowViewModel>();
            var ansicht = new HauptansichtViewModel(
                haupt.Sammlung, sp.GetRequiredService<IPdfLesedienst>(), sp.GetRequiredService<IEinstellungenDienst>());
            haupt.ZustandGeaendert += (_, _) => ansicht.Aktualisieren();
            haupt.Hauptansicht = ansicht;
            return ansicht;
        });
        services.AddSingleton<SammelspalteViewModel>(sp =>
        {
            var haupt = sp.GetRequiredService<MainWindowViewModel>();
            // Hauptansicht zuerst auflösen: Ihre Kacheln müssen bei ZustandGeaendert vor der Spalte aktuell sein.
            var ansicht = sp.GetRequiredService<HauptansichtViewModel>();
            var spalte = new SammelspalteViewModel(haupt, ansicht, sp.GetRequiredService<IEinstellungenDienst>());
            haupt.Sammelspalte = spalte;
            return spalte;
        });
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }
}
