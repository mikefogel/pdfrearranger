using PdfArranger.Core.Dienste;
using PdfArranger.Tests.Pdf;

namespace PdfArranger.Tests.E2E;

/// <summary>spec/laden.md mit echtem PDFium und echter Leerseiten-Erkennung.</summary>
public sealed class LadenE2ETests : IDisposable
{
    private readonly E2EUmgebung _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Mehrere_PDFs_werden_in_Dateireihenfolge_angehaengt()
    {
        var a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102));
        var b = _e.Ablegen("b.pdf", Pdfs.Mit(201));

        var ergebnis = await _e.Laden(a, b);

        Assert.Equal(3, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal([(a, 1), (a, 2), (b, 1)], _e.Sammlung.Blaetter.Select(x => (x.Quelldatei, x.Seitennummer)));
        Assert.Empty(_e.Meldungen.Informationen);
    }

    [Fact]
    public async Task Nachladen_haengt_hinten_an_und_laesst_Zustand_unveraendert()
    {
        var a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102, 103));
        var b = _e.Ablegen("b.pdf", Pdfs.Mit(201, 202));
        await _e.Laden(a);
        _e.Markierung.Klick(_e.Blatt(a, 3).Id);
        _e.Markierung.Klick(_e.Blatt(a, 1).Id);
        _e.Bearbeitung.NachRechtsDrehen(_e.Blatt(a, 2).Id);
        var spalteVorher = _e.Sammlung.Blaetter.Select(x => x.Id).ToList();

        await _e.Laden(b);

        Assert.Equal(spalteVorher, _e.Sammlung.Blaetter.Take(3).Select(x => x.Id));
        Assert.Equal([(b, 1), (b, 2)], _e.Sammlung.Blaetter.Skip(3).Select(x => (x.Quelldatei, x.Seitennummer)));
        Assert.Equal(2, _e.Sammlung.AnzahlMarkiert);
        Assert.Equal([(a, 3), (a, 1)], _e.Sammlung.MarkierteBlaetter.Select(x => (x.Quelldatei, x.Seitennummer)));
        Assert.Equal(90, _e.Blatt(a, 2).Drehung.Grad);
        Assert.False(_e.Sammlung.IstMarkiert(_e.Blatt(b, 1).Id));
    }

    [Fact]
    public async Task Gleiche_Datei_mehrfach_ergibt_weitere_Blaetter_mit_eigener_Id()
    {
        var a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102));

        await _e.Laden(a);
        await _e.Laden(a, a);

        Assert.Equal(6, _e.Sammlung.Anzahl);
        Assert.Equal(6, _e.Sammlung.Blaetter.Select(x => x.Id).Distinct().Count());
        Assert.Equal([1, 2, 1, 2, 1, 2], _e.Sammlung.Blaetter.Select(x => x.Seitennummer));
    }

    [Fact]
    public async Task Leerseiten_werden_uebersprungen_gezaehlt_und_gemeldet()
    {
        var pfad = _e.Ablegen("mix.pdf", Pdfs.Bauen([Pdfs.Leer(100), Pdfs.Inhalt(101), Pdfs.Leer(102), Pdfs.Leer(103), Pdfs.Inhalt(104)]));

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(3, ergebnis.UebersprungeneLeerblaetter);
        Assert.Equal(2, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal([2, 5], _e.Sammlung.Blaetter.Select(x => x.Seitennummer));
        Assert.Contains("3 leere Blätter übersprungen", _e.Meldungen.Informationen);
    }

    [Fact]
    public async Task Einzelne_Leerseite_wird_im_Singular_gemeldet()
    {
        var pfad = _e.Ablegen("mix.pdf", Pdfs.Bauen([Pdfs.Inhalt(101), Pdfs.Leer(102)]));

        await _e.Laden(pfad);

        Assert.Contains("1 leeres Blatt übersprungen", _e.Meldungen.Informationen);
    }

    [Fact]
    public async Task Weisse_Flaeche_ist_leer_Inhalt_bleibt()
    {
        var weiss = _e.Ablegen("w.pdf", WeisseSeite());
        var inhalt = _e.Ablegen("i.pdf", Pdfs.Mit(101));

        var ergebnis = await _e.Laden(weiss, inhalt);

        Assert.Equal(1, ergebnis.UebersprungeneLeerblaetter);
        Assert.Equal([inhalt], _e.Sammlung.Blaetter.Select(x => x.Quelldatei));
    }

    [Fact]
    public async Task Datei_nur_aus_Leerseiten_liefert_keine_Blaetter_aber_keinen_Fehler()
    {
        var pfad = _e.Ablegen("leer.pdf", Pdfs.Bauen([Pdfs.Leer(100), Pdfs.Leer(101)]));

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(0, _e.Sammlung.Anzahl);
        Assert.Equal(2, ergebnis.UebersprungeneLeerblaetter);
        Assert.Empty(ergebnis.FehlerhafteDateien);
    }

    [Fact]
    public async Task Defekte_Passwort_und_NichtPDF_Dateien_werden_gemeldet_und_der_Rest_geladen()
    {
        var gut1 = _e.Ablegen("gut1.pdf", Pdfs.Mit(101));
        var defekt = _e.Ablegen("defekt.pdf", TestPdfs.Defekt());
        var passwort = _e.Ablegen("geheim.pdf", TestPdfs.Passwortgeschuetzt("geheim"));
        var text = _e.Ablegen("notiz.txt", "hallo"u8.ToArray());
        var gut2 = _e.Ablegen("gut2.pdf", Pdfs.Mit(201));

        var ergebnis = await _e.Laden(gut1, defekt, passwort, text, gut2);

        Assert.Equal(2, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal(["defekt.pdf", "geheim.pdf"], ergebnis.FehlerhafteDateien);
        Assert.Equal(["notiz.txt"], ergebnis.IgnorierteDateien);
        Assert.Equal([gut1, gut2], _e.Sammlung.Blaetter.Select(x => x.Quelldatei));
        Assert.Contains(_e.Meldungen.Fehler, f => f.Contains("defekt.pdf") && f.Contains("defekt"));
        Assert.Contains(_e.Meldungen.Fehler, f => f.Contains("geheim.pdf") && f.Contains("passwortgeschützt"));
        Assert.Contains(_e.Meldungen.Informationen, m => m.Contains("notiz.txt"));
    }

    [Fact]
    public async Task Datei_mit_PDF_Endung_aber_beliebigem_Inhalt_ist_fehlerhaft()
    {
        var pfad = _e.Ablegen("bild.pdf", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3]);

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(["bild.pdf"], ergebnis.FehlerhafteDateien);
        Assert.Equal(0, _e.Sammlung.Anzahl);
    }

    [Fact]
    public async Task Leere_Datei_mit_PDF_Endung_ist_fehlerhaft()
    {
        var pfad = _e.Ablegen("null.pdf", []);

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(["null.pdf"], ergebnis.FehlerhafteDateien);
    }

    [Fact]
    public async Task Fehlende_Datei_wird_als_fehlerhaft_gemeldet_und_der_Rest_geladen()
    {
        var gut = _e.Ablegen("gut.pdf", Pdfs.Mit(101));

        var ergebnis = await _e.Laden(_e.Pfad("gibtsnicht.pdf"), gut);

        Assert.Equal(["gibtsnicht.pdf"], ergebnis.FehlerhafteDateien);
        Assert.Equal(1, _e.Sammlung.Anzahl);
    }

    [Fact]
    public async Task Gross_geschriebene_Endung_PDF_wird_geladen()
    {
        var pfad = _e.Ablegen("GROSS.PDF", Pdfs.Mit(101));

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(1, ergebnis.HinzugefuegteBlaetter);
    }

    [Fact]
    public async Task Pfad_mit_Umlauten_und_Leerzeichen_wird_geladen()
    {
        var pfad = _e.Ablegen("Äpfel & Birnen ü.pdf", Pdfs.Mit(101, 102));

        var ergebnis = await _e.Laden(pfad);

        Assert.Equal(2, ergebnis.HinzugefuegteBlaetter);
    }

    [Fact]
    public async Task Quelle_mit_Rotation_wird_geladen_und_Blatt_hat_keine_Nutzerdrehung()
    {
        var pfad = _e.Ablegen("rot.pdf", Pdfs.Bauen([Pdfs.Inhalt(101, 90)]));

        await _e.Laden(pfad);

        Assert.Equal(0, _e.Sammlung.Blaetter[0].Drehung.Grad);
    }

    [Fact]
    public async Task Original_bleibt_beim_Laden_unveraendert()
    {
        var pfad = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102));
        var vorher = File.ReadAllBytes(pfad);

        await _e.Laden(pfad);

        Assert.Equal(vorher, File.ReadAllBytes(pfad));
    }

    [Fact]
    public async Task Abbruch_beim_Laden_wirft_und_laesst_keine_Teilmenge_der_Datei_zurueck()
    {
        var pfad = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102, 103));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _e.Lader.LadeAsync(_e.Sammlung, [pfad], cts.Token));

        Assert.Equal(0, _e.Sammlung.Anzahl);
    }

    /// <summary>Seite mit weißer Vollfläche als Vektor (hat Seitenobjekte, aber keinen sichtbaren Inhalt).</summary>
    private static byte[] WeisseSeite()
    {
        using var doc = new PdfSharp.Pdf.PdfDocument();
        var seite = doc.AddPage();
        using (var gfx = PdfSharp.Drawing.XGraphics.FromPdfPage(seite))
            gfx.DrawRectangle(PdfSharp.Drawing.XBrushes.White, 0, 0, seite.Width.Point, seite.Height.Point);
        using var ms = new MemoryStream();
        doc.Save(ms, closeStream: false);
        return ms.ToArray();
    }
}
