using System.Globalization;
using System.Text;
using PdfArranger.Pdf;
using PdfArranger.Tests.Pdf;

namespace PdfArranger.Tests.Leer;

public sealed class PdfiumBlattPrueferTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("pdfarranger-leer-").FullName;
    private readonly PdfiumBlattPruefer _pruefer = new(new PdfiumLesedienst());

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private string Ablegen(byte[] inhalt)
    {
        var pfad = Path.Combine(_ordner, Guid.NewGuid() + ".pdf");
        File.WriteAllBytes(pfad, inhalt);
        return pfad;
    }

    /// <summary>Einseitiges PDF mit frei wählbarem Seiteninhalt (Content-Stream).</summary>
    private static byte[] MitInhalt(string inhalt)
    {
        string[] objekte =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 400 560] /Contents 4 0 R /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> >> >> >>",
            $"<< /Length {inhalt.Length} >>\nstream\n{inhalt}\nendstream",
        ];
        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objekte.Length; i++)
        {
            offsets.Add(sb.Length);
            sb.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objekte[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append(CultureInfo.InvariantCulture, $"xref\n0 {objekte.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append(CultureInfo.InvariantCulture, $"{o:D10} 00000 n \n");
        sb.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objekte.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }

    [Fact]
    public async Task Seite_ohne_Objekte_ist_leer() =>
        Assert.True(await _pruefer.IstLeerAsync(Ablegen(MitInhalt("")), 1));

    [Fact]
    public async Task Weisse_Flaeche_als_Vektor_ist_leer() =>
        Assert.True(await _pruefer.IstLeerAsync(Ablegen(MitInhalt("1 1 1 rg 0 0 400 560 re f")), 1));

    [Fact]
    public async Task Weisser_Text_ist_leer() =>
        Assert.True(await _pruefer.IstLeerAsync(Ablegen(MitInhalt("1 1 1 rg BT /F1 24 Tf 50 300 Td (Unsichtbar) Tj ET")), 1));

    [Fact]
    public async Task Sichtbarer_Text_ist_Inhalt() =>
        Assert.False(await _pruefer.IstLeerAsync(Ablegen(MitInhalt("0 g BT /F1 24 Tf 50 300 Td (Hallo Welt) Tj ET")), 1));

    [Fact]
    public async Task Duenne_Vektorlinie_ist_Inhalt() =>
        Assert.False(await _pruefer.IstLeerAsync(Ablegen(MitInhalt("0 G 0.5 w 50 300 m 350 300 l S")), 1));

    [Fact]
    public async Task Test_PDF_mit_Rechteck_ist_Inhalt() =>
        Assert.False(await _pruefer.IstLeerAsync(Ablegen(TestPdfs.Normal((200, 300))), 1));

    [Fact]
    public async Task Defekte_Datei_wirft_PdfLeseException() =>
        await Assert.ThrowsAsync<PdfArranger.Core.Dienste.PdfLeseException>(
            () => _pruefer.IstLeerAsync(Ablegen(TestPdfs.Defekt()), 1));

    [Fact]
    public async Task Nicht_vorhandene_Seite_wirft()
    {
        var pfad = Ablegen(MitInhalt(""));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _pruefer.IstLeerAsync(pfad, 2));
    }
}
