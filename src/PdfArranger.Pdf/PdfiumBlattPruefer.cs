using PDFiumCore;
using PdfArranger.Core.Dienste;

namespace PdfArranger.Pdf;

/// <summary>
/// <see cref="IBlattPruefer"/>: Strukturprüfung über PDFium (Seite ohne Seitenobjekte und ohne Annotationen ist
/// sicher leer, ohne Rendern), sonst Bildprüfung des gerenderten Blatts. Seitenobjekte allein machen ein Blatt
/// nicht zum Inhalt (z. B. weißer Text, leere Scans), daher entscheidet bei vorhandenen Objekten das Bild.
/// </summary>
public sealed class PdfiumBlattPruefer(IPdfLesedienst lesedienst, BlattPruefOptionen? optionen = null) : IBlattPruefer
{
    private readonly IPdfLesedienst _lesedienst = lesedienst ?? throw new ArgumentNullException(nameof(lesedienst));
    private readonly BlattPruefOptionen _optionen = optionen ?? BlattPruefOptionen.Standard;
    private readonly BildPruefer _bildPruefer = new(optionen);

    public async Task<bool> IstLeerAsync(string pfad, int seitennummer, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pfad);
        ArgumentOutOfRangeException.ThrowIfLessThan(seitennummer, 1);

        if (await Task.Run(() => OhneStruktur(pfad, seitennummer, ct), ct).ConfigureAwait(false))
            return true;
        var bild = await _lesedienst.RendereSeiteAsync(pfad, seitennummer, _optionen.RenderBreite, ct).ConfigureAwait(false);
        return _bildPruefer.IstLeer(bild);
    }

    private static bool OhneStruktur(string pfad, int seitennummer, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (PdfiumLaufzeit.Sperre)
        {
            using var dokument = PdfiumLesedienst.Dokument.Oeffnen(pfad);
            if (seitennummer > fpdfview.FPDF_GetPageCount(dokument.Handle))
                throw new ArgumentOutOfRangeException(nameof(seitennummer), seitennummer, "Seite existiert nicht.");
            var seite = fpdfview.FPDF_LoadPage(dokument.Handle, seitennummer - 1)
                ?? throw new PdfLeseException(Path.GetFileName(pfad), PdfFehlerGrund.Defekt);
            try
            {
                return fpdf_edit.FPDFPageCountObjects(seite) == 0 && fpdf_annot.FPDFPageGetAnnotCount(seite) == 0;
            }
            finally
            {
                fpdfview.FPDF_ClosePage(seite);
            }
        }
    }
}
