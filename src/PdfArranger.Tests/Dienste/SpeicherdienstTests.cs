using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.Dienste;

public class SpeicherdienstTests
{
    private readonly FakePdfSchreibdienst _schreiber = new();
    private readonly FakeDateiDialogDienst _dialog = new() { Zieldatei = "out.pdf" };
    private readonly FakeMeldungsDienst _meldungen = new();
    private readonly FakeEinstellungenDienst _einstellungen = new();
    private readonly Sammlung _sammlung = new();
    private bool _zielVorhanden;
    private readonly Blatt _a = new("a.pdf", 1), _b = new("a.pdf", 2), _c = new("b.pdf", 1);

    public SpeicherdienstTests()
    {
        foreach (var blatt in new[] { _a, _b, _c })
            _sammlung.Hinzufuegen(blatt);
    }

    private Speicherdienst Dienst() => new(_schreiber, _dialog, _meldungen, _einstellungen, _ => _zielVorhanden);

    [Fact]
    public async Task Ohne_Markierung_ist_Speichern_nicht_moeglich()
    {
        var dienst = Dienst();

        Assert.False(dienst.KannSpeichern(_sammlung));
        var ergebnis = await dienst.SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.NichtMoeglich, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
        Assert.Null(_dialog.ZuletztVorbelegt);
    }

    [Fact]
    public async Task Markierte_Blaetter_werden_in_Spaltenreihenfolge_geschrieben()
    {
        _sammlung.Markieren(_c.Id);
        _sammlung.Markieren(_a.Id);
        var erwartet = _sammlung.MarkierteBlaetter.Select(b => b.Id).ToList();

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        var aufruf = Assert.Single(_schreiber.Aufrufe);
        Assert.Equal("out.pdf", aufruf.Zieldatei);
        Assert.Equal(erwartet, aufruf.Blaetter.Select(b => b.Id));
        Assert.Equal(2, ergebnis.GespeicherteBlaetter);
    }

    [Fact]
    public async Task Drehung_wird_mitgegeben()
    {
        _sammlung.Markieren(_a.Id);
        _sammlung.Ersetzen(_a.NachRechtsGedreht());

        await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(_a.NachRechtsGedreht().Drehung, _schreiber.Aufrufe[0].Blaetter[0].Drehung);
    }

    [Fact]
    public async Task Option_an_entfernt_gespeicherte_Blaetter_nach_Erfolg()
    {
        _dialog.GespeicherteEntfernen = true;
        _sammlung.Markieren(_a.Id);
        _sammlung.Markieren(_c.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.True(ergebnis.AusSammlungEntfernt);
        Assert.Equal([_b.Id], _sammlung.Blaetter.Select(b => b.Id));
        Assert.Equal(0, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Option_aus_behaelt_Blaetter_und_Markierungen()
    {
        _dialog.GespeicherteEntfernen = false;
        _sammlung.Markieren(_a.Id);
        _sammlung.Markieren(_c.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.False(ergebnis.AusSammlungEntfernt);
        Assert.Equal(3, _sammlung.Anzahl);
        Assert.Equal(2, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Fehler_laesst_Zustand_unveraendert_und_meldet()
    {
        _dialog.GespeicherteEntfernen = true;
        _sammlung.Markieren(_a.Id);
        _schreiber.FehlerMeldung = "Platte voll";

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Equal(3, _sammlung.Anzahl);
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
        Assert.Contains("Platte voll", Assert.Single(_meldungen.Fehler));
    }

    [Fact]
    public async Task Abbruch_im_Dialog_aendert_nichts()
    {
        _dialog.Zieldatei = null;
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Abgebrochen, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
        Assert.Equal(3, _sammlung.Anzahl);
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
        Assert.Equal(0, _einstellungen.Speichervorgaenge);
    }

    [Fact]
    public async Task Vorhandene_Zieldatei_wird_nach_Bestaetigung_ueberschrieben()
    {
        _zielVorhanden = true;
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(["out.pdf"], _meldungen.Rueckfragen);
        Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        Assert.Single(_schreiber.Aufrufe);
    }

    [Fact]
    public async Task Abgelehntes_Ueberschreiben_schreibt_nichts_und_aendert_nichts()
    {
        _zielVorhanden = true;
        _meldungen.UeberschreibenErlauben = false;
        _dialog.GespeicherteEntfernen = true;
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Abgebrochen, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
        Assert.Equal(3, _sammlung.Anzahl);
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Ziel_gleich_geladene_Quelle_wird_abgelehnt_ohne_Rueckfrage_und_ohne_Schreiben()
    {
        _zielVorhanden = true;
        _dialog.Zieldatei = "a.pdf";
        _dialog.GespeicherteEntfernen = true;
        _sammlung.Markieren(_c.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
        Assert.Empty(_meldungen.Rueckfragen);
        Assert.Contains("geladene Quelle", Assert.Single(_meldungen.Fehler));
        Assert.Equal(3, _sammlung.Anzahl);
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Ziel_gleich_Quelle_mit_anderer_Schreibweise_des_Pfads_wird_abgelehnt()
    {
        _dialog.Zieldatei = Path.Combine(".", "sub", "..", "a.pdf");
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
    }

    [Fact]
    public async Task Gross_Kleinschreibung_zaehlt_nur_unter_Linux()
    {
        _dialog.Zieldatei = "A.PDF";
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
            Assert.Empty(_schreiber.Aufrufe);
        }
        else
        {
            Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        }
    }

    [Fact]
    public async Task Ziel_gleich_nicht_markierte_geladene_Quelle_wird_abgelehnt()
    {
        _dialog.Zieldatei = "b.pdf";
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Empty(_schreiber.Aufrufe);
    }

    [Fact]
    public async Task Anderes_Ziel_bleibt_erlaubt()
    {
        _dialog.Zieldatei = "neu.pdf";
        _sammlung.Markieren(_a.Id);

        var ergebnis = await Dienst().SpeichernAsync(_sammlung);

        Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        Assert.Empty(_meldungen.Fehler);
    }

    [Fact]
    public async Task Neue_Zieldatei_loest_keine_Rueckfrage_aus()
    {
        _sammlung.Markieren(_a.Id);

        await Dienst().SpeichernAsync(_sammlung);

        Assert.Empty(_meldungen.Rueckfragen);
    }

    [Fact]
    public async Task Gewaehlte_Option_wird_gemerkt_und_beim_naechsten_Mal_vorbelegt()
    {
        _dialog.GespeicherteEntfernen = false;
        _sammlung.Markieren(_a.Id);
        var dienst = Dienst();
        await dienst.SpeichernAsync(_sammlung);
        Assert.True(_dialog.ZuletztVorbelegt);

        _dialog.GespeicherteEntfernen = null;
        await dienst.SpeichernAsync(_sammlung);

        Assert.False(_dialog.ZuletztVorbelegt);
        Assert.False((await _einstellungen.LadenAsync()).GespeicherteEntfernen);
    }
}
