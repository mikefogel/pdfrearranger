using Microsoft.Extensions.DependencyInjection;
using PdfArranger.Core.Dienste;

namespace PdfArranger.Pdf;

public static class PdfServiceCollectionExtensions
{
    /// <summary>Registriert die PDFium-basierten PDF-Dienste.</summary>
    public static IServiceCollection AddPdfArrangerPdf(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IPdfLesedienst, PdfiumLesedienst>();
        return services;
    }
}
