using PdfArranger.Core.Dienste;
using PdfArranger.Pdf;

namespace PdfArranger.Tests.Pdf;

public sealed class PdfiumLesedienstTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("pdfarranger-test-").FullName;
    private readonly PdfiumLesedienst _dienst = new();

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private string Ablegen(string name, byte[] inhalt)
    {
        var pfad = Path.Combine(_ordner, name);
        File.WriteAllBytes(pfad, inhalt);
        return pfad;
    }

    [Fact]
    public async Task Seitenzahl_wird_geliefert()
    {
        var pfad = Ablegen("drei äö.pdf", TestPdfs.Normal((200, 300), (300, 200), (100, 100)));
        Assert.Equal(3, await _dienst.LeseSeitenzahlAsync(pfad));
    }

    [Fact]
    public async Task Rendern_folgt_Zielbreite_und_Seitenverhaeltnis()
    {
        var pfad = Ablegen("a.pdf", TestPdfs.Normal((200, 300), (300, 150)));

        var hoch = await _dienst.RendereSeiteAsync(pfad, 1, 100);
        var quer = await _dienst.RendereSeiteAsync(pfad, 2, 120);

        Assert.Equal((100, 150), (hoch.Breite, hoch.Hoehe));
        Assert.Equal((120, 60), (quer.Breite, quer.Hoehe));
    }

    [Fact]
    public async Task Gerenderte_Seite_zeigt_Inhalt_auf_weissem_Grund()
    {
        var pfad = Ablegen("a.pdf", TestPdfs.Normal((200, 300)));

        var bild = await _dienst.RendereSeiteAsync(pfad, 1, 200); // 1 Pixel je pt

        // Rechteck (10,10)-(90,50) liegt in PDF-Koordinaten unten links, im Bild also unten links.
        Assert.Equal(0, Pixel(bild, 50, 300 - 30).B);
        Assert.Equal(255, Pixel(bild, 150, 50).B);
    }

    [Fact]
    public async Task Defekte_Datei_wirft_PdfLeseException_mit_Dateiname()
    {
        var pfad = Ablegen("kaputt.pdf", TestPdfs.Defekt());

        var ex = await Assert.ThrowsAsync<PdfLeseException>(() => _dienst.LeseSeitenzahlAsync(pfad));

        Assert.Equal("kaputt.pdf", ex.Dateiname);
        Assert.Equal(PdfFehlerGrund.Defekt, ex.Grund);
    }

    [Fact]
    public async Task Fehlende_Datei_wirft_PdfLeseException()
    {
        var pfad = Path.Combine(_ordner, "gibtsnicht.pdf");
        var ex = await Assert.ThrowsAsync<PdfLeseException>(() => _dienst.RendereSeiteAsync(pfad, 1, 50));
        Assert.Equal("gibtsnicht.pdf", ex.Dateiname);
    }

    [Fact]
    public async Task Passwortgeschuetzte_Datei_wirft_PdfLeseException_PasswortGeschuetzt()
    {
        var pfad = Ablegen("geheim.pdf", TestPdfs.Passwortgeschuetzt("sesam"));

        var ex = await Assert.ThrowsAsync<PdfLeseException>(() => _dienst.RendereSeiteAsync(pfad, 1, 50));

        Assert.Equal("geheim.pdf", ex.Dateiname);
        Assert.Equal(PdfFehlerGrund.PasswortGeschuetzt, ex.Grund);
    }

    [Fact]
    public async Task Seite_ausserhalb_des_Bereichs_wird_abgelehnt()
    {
        var pfad = Ablegen("a.pdf", TestPdfs.Normal((100, 100)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _dienst.RendereSeiteAsync(pfad, 2, 50));
    }

    [Fact]
    public async Task Parallele_Zugriffe_sind_sicher()
    {
        var pfad = Ablegen("a.pdf", TestPdfs.Normal((200, 300), (200, 300)));
        var aufgaben = Enumerable.Range(0, 20).Select(i => _dienst.RendereSeiteAsync(pfad, 1 + i % 2, 80));
        var bilder = await Task.WhenAll(aufgaben);
        Assert.All(bilder, b => Assert.Equal((80, 120), (b.Breite, b.Hoehe)));
    }

    private static (byte B, byte G, byte R) Pixel(Bilddaten bild, int x, int y)
    {
        var i = (y * bild.Breite + x) * Bilddaten.BytesProPixel;
        return (bild.Pixel[i], bild.Pixel[i + 1], bild.Pixel[i + 2]);
    }
}
