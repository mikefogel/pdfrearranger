using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.Dienste;

public class LadedienstTests
{
    private readonly FakePdfLesedienst _lesedienst = new();
    private readonly FakeBlattPruefer _pruefer = new();
    private readonly FakeMeldungsDienst _meldungen = new();
    private readonly Sammlung _sammlung = new();

    private Ladedienst Dienst() => new(_lesedienst, _pruefer, _meldungen);

    [Fact]
    public async Task Mehrere_Dateien_werden_der_Reihe_nach_angehaengt()
    {
        _lesedienst.MitPdf("a.pdf", 2).MitPdf("b.pdf", 1);

        var ergebnis = await Dienst().LadeAsync(_sammlung, ["a.pdf", "b.pdf"]);

        Assert.Equal(3, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal(["a.pdf", "a.pdf", "b.pdf"], _sammlung.Blaetter.Select(b => b.Quelldatei));
        Assert.Equal([1, 2, 1], _sammlung.Blaetter.Select(b => b.Seitennummer));
    }

    [Fact]
    public async Task Leerblaetter_werden_uebersprungen_gezaehlt_und_gemeldet()
    {
        _lesedienst.MitPdf("a.pdf", 4);
        _pruefer.MitLeerblatt("a.pdf", 1).MitLeerblatt("a.pdf", 3).MitLeerblatt("a.pdf", 4);

        var ergebnis = await Dienst().LadeAsync(_sammlung, ["a.pdf"]);

        Assert.Equal(3, ergebnis.UebersprungeneLeerblaetter);
        Assert.Equal([2], _sammlung.Blaetter.Select(b => b.Seitennummer));
        Assert.Contains("3 leere Blätter übersprungen", _meldungen.Informationen);
    }

    [Fact]
    public async Task Ohne_Leerblaetter_gibt_es_keine_Meldung()
    {
        _lesedienst.MitPdf("a.pdf", 1);

        await Dienst().LadeAsync(_sammlung, ["a.pdf"]);

        Assert.Empty(_meldungen.Informationen);
    }

    [Fact]
    public async Task Defekte_und_passwortgeschuetzte_Dateien_werden_gemeldet_die_uebrigen_geladen()
    {
        _lesedienst.MitPdf("a.pdf", 1).MitFehler("kaputt.pdf", PdfFehlerGrund.Defekt)
            .MitFehler("geheim.pdf", PdfFehlerGrund.PasswortGeschuetzt).MitPdf("b.pdf", 1);

        var ergebnis = await Dienst().LadeAsync(_sammlung, ["a.pdf", "kaputt.pdf", "geheim.pdf", "b.pdf"]);

        Assert.Equal(2, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal(["kaputt.pdf", "geheim.pdf"], ergebnis.FehlerhafteDateien);
        Assert.Equal(2, _meldungen.Fehler.Count);
        Assert.Contains("kaputt.pdf", _meldungen.Fehler[0]);
        Assert.Contains("geheim.pdf", _meldungen.Fehler[1]);
    }

    [Fact]
    public async Task Fehler_im_Pruefer_laesst_von_der_Datei_nichts_zurueck()
    {
        _lesedienst.MitPdf("a.pdf", 2).MitPdf("b.pdf", 1);
        _pruefer.MitFehler("a.pdf", PdfFehlerGrund.Defekt);

        var ergebnis = await Dienst().LadeAsync(_sammlung, ["a.pdf", "b.pdf"]);

        Assert.Equal(["b.pdf"], _sammlung.Blaetter.Select(b => b.Quelldatei));
        Assert.Equal(["a.pdf"], ergebnis.FehlerhafteDateien);
    }

    [Fact]
    public async Task Nicht_PDF_Dateien_werden_ignoriert_und_gemeldet()
    {
        _lesedienst.MitPdf("a.pdf", 1);

        var ergebnis = await Dienst().LadeAsync(_sammlung, ["bild.png", "A.PDF", "a.pdf"]);

        Assert.Equal(["bild.png"], ergebnis.IgnorierteDateien);
        Assert.Contains(_meldungen.Informationen, m => m.Contains("bild.png"));
        Assert.Equal(1, _sammlung.Anzahl);
    }

    [Fact]
    public async Task Nachladen_haengt_hinten_an_und_laesst_Zustand_unveraendert()
    {
        _lesedienst.MitPdf("a.pdf", 3).MitPdf("b.pdf", 2);
        await Dienst().LadeAsync(_sammlung, ["a.pdf"]);
        var zweites = _sammlung.Blaetter[1].Id;
        _sammlung.Markieren(zweites);
        var vorher = _sammlung.Blaetter.ToList();

        await Dienst().LadeAsync(_sammlung, ["b.pdf"]);

        Assert.Equal(5, _sammlung.Anzahl);
        Assert.Equal(vorher, _sammlung.Blaetter.Take(3));
        Assert.Equal(["b.pdf", "b.pdf"], _sammlung.Blaetter.Skip(3).Select(b => b.Quelldatei));
        Assert.True(_sammlung.IstMarkiert(zweites));
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Gleiche_Datei_mehrfach_ergibt_neue_Blatt_Ids()
    {
        _lesedienst.MitPdf("a.pdf", 2);

        await Dienst().LadeAsync(_sammlung, ["a.pdf", "a.pdf"]);

        Assert.Equal(4, _sammlung.Anzahl);
        Assert.Equal(4, _sammlung.Blaetter.Select(b => b.Id).Distinct().Count());
    }

    [Fact]
    public async Task Abbruch_wirft_und_laesst_unvollstaendige_Datei_weg()
    {
        _lesedienst.MitPdf("a.pdf", 1).MitPdf("b.pdf", 1);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Dienst().LadeAsync(_sammlung, ["a.pdf", "b.pdf"], cts.Token));

        Assert.Equal(0, _sammlung.Anzahl);
    }

    [Fact]
    public async Task Abbruch_waehrend_der_Pruefung_behaelt_fertige_Dateien()
    {
        _lesedienst.MitPdf("a.pdf", 1).MitPdf("b.pdf", 1);
        using var cts = new CancellationTokenSource();
        var pruefer = new AbbrechenderPruefer(cts, "b.pdf");
        var dienst = new Ladedienst(_lesedienst, pruefer, _meldungen);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => dienst.LadeAsync(_sammlung, ["a.pdf", "b.pdf"], cts.Token));

        Assert.Equal(["a.pdf"], _sammlung.Blaetter.Select(b => b.Quelldatei));
    }

    private sealed class AbbrechenderPruefer(CancellationTokenSource cts, string abbruchBei) : IBlattPruefer
    {
        public Task<bool> IstLeerAsync(string pfad, int seitennummer, CancellationToken ct = default)
        {
            if (pfad == abbruchBei)
                cts.Cancel();
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(false);
        }
    }
}
