using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.Dienste;

public class FakeTests
{
    [Fact]
    public async Task Lesedienst_liefert_Seitenzahl_und_Bild()
    {
        var dienst = new FakePdfLesedienst().MitPdf("a.pdf", 3);
        Assert.Equal(3, await dienst.LeseSeitenzahlAsync("a.pdf"));
        var bild = await dienst.RendereSeiteAsync("a.pdf", 2, 100);
        Assert.Equal(100, bild.Breite);
    }

    [Theory]
    [InlineData(PdfFehlerGrund.Defekt)]
    [InlineData(PdfFehlerGrund.PasswortGeschuetzt)]
    public async Task Lesedienst_meldet_Fehler_mit_Dateiname(PdfFehlerGrund grund)
    {
        var dienst = new FakePdfLesedienst().MitFehler(Path.Combine("x", "kaputt.pdf"), grund);
        var ex = await Assert.ThrowsAsync<PdfLeseException>(() => dienst.LeseSeitenzahlAsync(Path.Combine("x", "kaputt.pdf")));
        Assert.Equal("kaputt.pdf", ex.Dateiname);
        Assert.Equal(grund, ex.Grund);
        Assert.Contains("kaputt.pdf", ex.Message);
    }

    [Fact]
    public async Task Schreibdienst_merkt_Reihenfolge_und_kann_scheitern()
    {
        var dienst = new FakePdfSchreibdienst();
        var b1 = new Blatt("a.pdf", 2, Drehung.AusGrad(90));
        var b2 = new Blatt("b.pdf", 1);
        await dienst.SchreibeAsync("out.pdf", [b2, b1]);
        Assert.Equal([b2, b1], dienst.Aufrufe.Single().Blaetter);

        dienst.FehlerMeldung = "voll";
        await Assert.ThrowsAsync<PdfSchreibException>(() => dienst.SchreibeAsync("out.pdf", [b1]));
        Assert.Single(dienst.Aufrufe);
    }

    [Fact]
    public async Task Einstellungen_Erststart_hat_Entfernen_an_und_Zoom_100()
    {
        var dienst = new FakeEinstellungenDienst();
        var e = await dienst.LadenAsync();
        Assert.True(e.GespeicherteEntfernen);
        Assert.Equal(100, e.ZoomProzent);

        await dienst.SpeichernAsync(e with { GespeicherteEntfernen = false, ZoomProzent = 175 });
        var neu = await dienst.LadenAsync();
        Assert.False(neu.GespeicherteEntfernen);
        Assert.Equal(175, neu.ZoomProzent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(325)]
    public void Einstellungen_lehnen_ungueltigen_Zoom_ab(int zoom) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Einstellungen { ZoomProzent = zoom });

    [Fact]
    public async Task Dateidialog_und_Meldungen_sind_steuerbar()
    {
        var dialog = new FakeDateiDialogDienst();
        Assert.Null(await dialog.ZielDateiWaehlenAsync(true));
        dialog.Zieldatei = "o.pdf";
        var wahl = await dialog.ZielDateiWaehlenAsync(true);
        Assert.Equal(new SpeicherAuswahl("o.pdf", true), wahl);
        Assert.Throws<ArgumentException>(() => new SpeicherAuswahl(" ", true));

        var meldungen = new FakeMeldungsDienst { UeberschreibenErlauben = false };
        Assert.False(await meldungen.UeberschreibenBestaetigenAsync("o.pdf"));
        meldungen.Informieren("i");
        meldungen.FehlerMelden("f");
        Assert.Equal(["o.pdf"], meldungen.Rueckfragen);
        Assert.Single(meldungen.Informationen);
        Assert.Single(meldungen.Fehler);
    }

    [Fact]
    public void Bilddaten_pruefen_Groesse()
    {
        Assert.Throws<ArgumentException>(() => new Bilddaten(2, 2, new byte[3]));
        Assert.Equal(1, new Bilddaten(1, 1, new byte[4]).Breite);
    }
}
