using Microsoft.Extensions.DependencyInjection;
using PdfArranger.Core.Dienste;
using PdfArranger.Pdf;

namespace PdfArranger.Tests.Pdf;

public sealed class PdfRegistrierungTests
{
    [Fact]
    public void AddPdfArrangerPdf_registriert_Lesedienst_als_Singleton()
    {
        using var provider = new ServiceCollection().AddPdfArrangerPdf().BuildServiceProvider();

        var a = provider.GetRequiredService<IPdfLesedienst>();

        Assert.IsType<PdfiumLesedienst>(a);
        Assert.Same(a, provider.GetRequiredService<IPdfLesedienst>());
    }
}
