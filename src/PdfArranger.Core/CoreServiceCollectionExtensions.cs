using Microsoft.Extensions.DependencyInjection;

namespace PdfArranger.Core;

/// <summary>Registriert die Dienste des Core-Projekts (ab AP3 mit Inhalt gefüllt).</summary>
public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddPdfArrangerCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<PdfArranger.Core.Dienste.IEinstellungenOrt, PdfArranger.Core.Dienste.BenutzerordnerEinstellungenOrt>();
        services.AddSingleton<PdfArranger.Core.Dienste.IEinstellungenDienst, PdfArranger.Core.Dienste.JsonEinstellungenDienst>();
        return services;
    }
}
