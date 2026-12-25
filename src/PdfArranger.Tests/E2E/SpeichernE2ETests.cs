using PdfArranger.Core.Dienste;
using PdfArranger.Pdf;
using PdfArranger.Tests.Pdf;
using PdfSharp.Pdf;
using System.Security.Cryptography;

namespace PdfArranger.Tests.E2E;

/// <summary>spec/speichern.md: echter Speicherdienst + PDFsharp-Schreibdienst, Ausgabe wird neu geöffnet.</summary>
public sealed class SpeichernE2ETests : IDisposable
{
    private readonly E2EUmgebung _e = new();
    private string _a = "";
    private string _b = "";

    public void Dispose() => _e.Dispose();

    private async Task Vorbereiten()
    {
        _a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102, 103));
        _b = _e.Ablegen("b.pdf", Pdfs.Mit(201, 202));
        await _e.Laden(_a, _b);
    }

    private void Klick(string datei, int seite) => _e.Markierung.Klick(_e.Blatt(datei, seite).Id);

    private string[] Dateien() => Directory.GetFiles(_e.Ordner).Select(Path.GetFileName).Order().ToArray()!;

    [Fact]
    public async Task Speichert_markierte_Blaetter_in_Markierungsreihenfolge_aus_mehreren_Quellen()
    {
        await Vorbereiten();
        Klick(_b, 2);
        Klick(_a, 1);
        Klick(_b, 1);
        var ziel = _e.Pfad("aus.pdf");

        var ergebnis = await _e.Speichern(ziel);

        Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        Assert.Equal(3, ergebnis.GespeicherteBlaetter);
        Assert.Equal([202, 101, 201], E2EUmgebung.Breiten(ziel));
    }

    [Fact]
    public async Task Speichert_in_Spaltenreihenfolge_nach_manuellem_Verschieben()
    {
        await Vorbereiten();
        Klick(_a, 1);
        Klick(_a, 2);
        Klick(_a, 3);
        _e.Sammlung.Verschieben(_e.Blatt(_a, 3).Id, 0);
        _e.Sammlung.Verschieben(_e.Blatt(_a, 1).Id, 2);
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        Assert.Equal([103, 102, 101], E2EUmgebung.Breiten(ziel));
    }

    [Fact]
    public async Task Nach_Aufheben_einer_Markierung_fehlt_das_Blatt_und_der_Rest_behaelt_Reihenfolge()
    {
        await Vorbereiten();
        Klick(_a, 3);
        Klick(_a, 1);
        Klick(_b, 2);
        Klick(_a, 1);
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        Assert.Equal([103, 202], E2EUmgebung.Breiten(ziel));
    }

    [Fact]
    public async Task Gleiche_Datei_mehrfach_geladen_wird_mehrfach_geschrieben()
    {
        var a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102));
        await _e.Laden(a, a);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        Assert.Equal([101, 102, 101, 102], E2EUmgebung.Breiten(ziel));
    }

    [Theory]
    [InlineData(0, 1, 90)]
    [InlineData(90, 1, 180)]
    [InlineData(270, 1, 0)]
    [InlineData(0, 2, 180)]
    [InlineData(90, 2, 270)]
    [InlineData(180, 4, 180)]
    public async Task Rechtsdrehungen_werden_zur_Quellrotation_addiert(int rotation, int anzahlRechts, int erwartet)
    {
        var q = _e.Ablegen("q.pdf", Pdfs.Bauen([Pdfs.Inhalt(101, rotation)]));
        await _e.Laden(q);
        var id = _e.Blatt(q, 1).Id;
        _e.Markierung.Klick(id);
        for (var i = 0; i < anzahlRechts; i++)
            _e.Bearbeitung.NachRechtsDrehen(id);
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        Assert.Equal([erwartet], E2EUmgebung.Rotationen(ziel));
    }

    [Fact]
    public async Task Links_drehen_zieht_von_der_Quellrotation_ab_modulo_360()
    {
        var q = _e.Ablegen("q.pdf", Pdfs.Bauen([Pdfs.Inhalt(101, 0), Pdfs.Inhalt(102, 90)]));
        await _e.Laden(q);
        _e.Markierung.AlleMarkieren();
        _e.Bearbeitung.MarkierteNachLinksDrehen();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        Assert.Equal([270, 0], E2EUmgebung.Rotationen(ziel));
    }

    [Fact]
    public async Task Ausgabe_ist_mit_PDFium_lesbar_und_renderbar()
    {
        await Vorbereiten();
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");
        await _e.Speichern(ziel);

        var lese = new PdfiumLesedienst();
        var seiten = await lese.LeseSeitenzahlAsync(ziel);
        var bild = await lese.RendereSeiteAsync(ziel, 1, 200);

        Assert.Equal(5, seiten);
        Assert.Equal(200, bild.Breite);
        Assert.False(await new PdfiumBlattPruefer(lese).IstLeerAsync(ziel, 1));
    }

    [Fact]
    public async Task Ausgabe_laesst_sich_erneut_laden_ohne_Verlust()
    {
        await Vorbereiten();
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");
        await _e.Speichern(ziel, entfernen: false);

        var zweite = new E2EUmgebung();
        try
        {
            var ergebnis = await zweite.Laden(ziel);
            Assert.Equal(5, ergebnis.HinzugefuegteBlaetter);
            Assert.Equal(0, ergebnis.UebersprungeneLeerblaetter);
        }
        finally
        {
            zweite.Dispose();
        }
    }

    [Fact]
    public async Task Pro_Speichervorgang_entsteht_genau_eine_Ausgabedatei_ohne_Reste()
    {
        await Vorbereiten();
        Klick(_a, 1);
        Klick(_b, 1);

        await _e.Speichern(_e.Pfad("aus.pdf"));

        Assert.Equal(["a.pdf", "aus.pdf", "b.pdf"], Dateien());
    }

    [Fact]
    public async Task Originaldateien_bleiben_byteweise_unveraendert_auch_mit_Drehung_und_Entfernen()
    {
        await Vorbereiten();
        var hashA = SHA256.HashData(File.ReadAllBytes(_a));
        var hashB = SHA256.HashData(File.ReadAllBytes(_b));
        Klick(_a, 2);
        Klick(_b, 1);
        _e.Bearbeitung.MarkierteNachRechtsDrehen();

        await _e.Speichern(_e.Pfad("aus.pdf"), entfernen: true);

        Assert.Equal(hashA, SHA256.HashData(File.ReadAllBytes(_a)));
        Assert.Equal(hashB, SHA256.HashData(File.ReadAllBytes(_b)));
    }

    [Fact]
    public async Task Ohne_Markierung_ist_Speichern_nicht_moeglich_und_es_entsteht_keine_Datei()
    {
        await Vorbereiten();

        Assert.False(_e.Speicher.KannSpeichern(_e.Sammlung));
        var ergebnis = await _e.Speichern(_e.Pfad("aus.pdf"));

        Assert.Equal(SpeicherStatus.NichtMoeglich, ergebnis.Status);
        Assert.False(File.Exists(_e.Pfad("aus.pdf")));
    }

    [Fact]
    public async Task Abbruch_im_Dialog_aendert_nichts()
    {
        await Vorbereiten();
        Klick(_a, 1);
        _e.Dialog.Zieldatei = null;

        var ergebnis = await _e.Speicher.SpeichernAsync(_e.Sammlung);

        Assert.Equal(SpeicherStatus.Abgebrochen, ergebnis.Status);
        Assert.Equal(5, _e.Sammlung.Anzahl);
        Assert.Equal(1, _e.Sammlung.AnzahlMarkiert);
        Assert.Equal(["a.pdf", "b.pdf"], Dateien());
    }

    [Fact]
    public async Task Vorhandene_Zieldatei_fragt_genau_einmal_und_bei_Nein_bleibt_sie_unveraendert()
    {
        await Vorbereiten();
        Klick(_a, 1);
        var ziel = _e.Ablegen("aus.pdf", [1, 2, 3]);
        _e.Meldungen.UeberschreibenErlauben = false;

        var ergebnis = await _e.Speichern(ziel);

        Assert.Equal(SpeicherStatus.Abgebrochen, ergebnis.Status);
        Assert.Equal([ziel], _e.Meldungen.Rueckfragen);
        Assert.Equal<byte>([1, 2, 3], File.ReadAllBytes(ziel));
        Assert.Equal(5, _e.Sammlung.Anzahl);
        Assert.Equal(1, _e.Sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Vorhandene_Zieldatei_wird_bei_Ja_ersetzt()
    {
        await Vorbereiten();
        Klick(_a, 2);
        var ziel = _e.Ablegen("aus.pdf", [1, 2, 3]);

        var ergebnis = await _e.Speichern(ziel);

        Assert.Equal(SpeicherStatus.Gespeichert, ergebnis.Status);
        Assert.Single(_e.Meldungen.Rueckfragen);
        Assert.Equal([102], E2EUmgebung.Breiten(ziel));
    }

    [Fact]
    public async Task Neue_Zieldatei_loest_keine_Rueckfrage_aus()
    {
        await Vorbereiten();
        Klick(_a, 1);

        await _e.Speichern(_e.Pfad("neu.pdf"));

        Assert.Empty(_e.Meldungen.Rueckfragen);
    }

    [Fact]
    public async Task Ziel_gleich_Quelldatei_wird_abgelehnt_auch_wenn_Ueberschreiben_verneint_wuerde()
    {
        await Vorbereiten();
        Klick(_a, 1);
        var vorher = File.ReadAllBytes(_a);
        _e.Meldungen.UeberschreibenErlauben = false;

        await _e.Speichern(_a);

        Assert.Equal(vorher, File.ReadAllBytes(_a));
        Assert.Empty(_e.Meldungen.Rueckfragen);
    }

    [Fact]
    public async Task Option_an_entfernt_gespeicherte_Blaetter_nach_Erfolg_Rest_bleibt()
    {
        await Vorbereiten();
        Klick(_a, 3);
        Klick(_b, 1);

        var ergebnis = await _e.Speichern(_e.Pfad("aus.pdf"), entfernen: true);

        Assert.True(ergebnis.AusSammlungEntfernt);
        Assert.Equal([(_a, 1), (_a, 2), (_b, 2)], _e.Sammlung.Blaetter.Select(b => (b.Quelldatei, b.Seitennummer)));
        Assert.Equal(0, _e.Sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Option_aus_behaelt_alle_Blaetter_Markierungen_und_Reihenfolge()
    {
        await Vorbereiten();
        Klick(_a, 3);
        Klick(_b, 1);
        var davor = _e.Sammlung.Blaetter.Select(b => b.Id).ToList();

        await _e.Speichern(_e.Pfad("aus.pdf"), entfernen: false);

        Assert.Equal(davor, _e.Sammlung.Blaetter.Select(b => b.Id));
        Assert.Equal([(_a, 3), (_b, 1)], _e.Sammlung.MarkierteBlaetter.Select(b => (b.Quelldatei, b.Seitennummer)));
    }

    [Fact]
    public async Task Fehler_beim_Schreiben_laesst_Zustand_unveraendert_auch_bei_aktiver_Option()
    {
        await Vorbereiten();
        Klick(_a, 2);
        Klick(_b, 2);
        var davor = _e.Sammlung.Blaetter.Select(b => b.Id).ToList();
        var ziel = Path.Combine(_e.Ordner, "gibtsnicht", "aus.pdf");

        var ergebnis = await _e.Speichern(ziel, entfernen: true);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Equal(davor, _e.Sammlung.Blaetter.Select(b => b.Id));
        Assert.Equal(2, _e.Sammlung.AnzahlMarkiert);
        Assert.Single(_e.Meldungen.Fehler);
        Assert.Equal(["a.pdf", "b.pdf"], Dateien());
    }

    [Fact]
    public async Task Quelle_nach_dem_Laden_geloescht_fuehrt_zu_Fehlermeldung_ohne_Teilausgabe()
    {
        await Vorbereiten();
        Klick(_a, 1);
        Klick(_b, 1);
        File.Delete(_b);
        var ziel = _e.Pfad("aus.pdf");

        var ergebnis = await _e.Speichern(ziel, entfernen: true);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.False(File.Exists(ziel));
        Assert.Equal(2, _e.Sammlung.AnzahlMarkiert);
        Assert.DoesNotContain(Directory.GetFiles(_e.Ordner), f => Path.GetFileName(f).EndsWith(".tmp"));
    }

    [Fact]
    public async Task Gewaehlte_Option_wird_in_den_Einstellungen_gemerkt()
    {
        await Vorbereiten();
        Klick(_a, 1);
        Assert.True((await _e.Einstellungen.LadenAsync()).GespeicherteEntfernen);

        await _e.Speichern(_e.Pfad("aus.pdf"), entfernen: false);

        Assert.False((await _e.Einstellungen.LadenAsync()).GespeicherteEntfernen);
        Assert.True(_e.Dialog.ZuletztVorbelegt);
    }

    [Fact]
    public async Task Gleiche_Metadaten_aller_Quellen_werden_uebernommen_Produzent_und_Datum_neu()
    {
        var m = _e.Ablegen("m1.pdf", Pdfs.Bauen([Pdfs.Inhalt(101)], Info("Titel", "Autor", "Betreff", "k1 k2", "Quellprogramm")));
        var n = _e.Ablegen("m2.pdf", Pdfs.Bauen([Pdfs.Inhalt(201)], Info("Titel", "Autor", "Betreff", "k1 k2", "Quellprogramm")));
        await _e.Laden(m, n);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");
        var vor = DateTime.UtcNow.AddMinutes(-1);

        await _e.Speichern(ziel);

        using var doc = E2EUmgebung.Oeffnen(ziel);
        Assert.Equal("Titel", doc.Info.Title);
        Assert.Equal("Autor", doc.Info.Author);
        Assert.Equal("Betreff", doc.Info.Subject);
        Assert.Equal("k1 k2", doc.Info.Keywords);
        Assert.Equal("Quellprogramm", doc.Info.Creator);
        Assert.Equal(PdfSharpSchreibdienst.Produzent, doc.Info.Elements.GetString("/Producer"));
        Assert.InRange(doc.Info.CreationDate.ToUniversalTime(), vor, DateTime.UtcNow.AddMinutes(1));
        Assert.InRange(doc.Info.ModificationDate.ToUniversalTime(), vor, DateTime.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task Unterschiedliche_Metadaten_bleiben_feldweise_leer_gleiche_Felder_bleiben()
    {
        var m = _e.Ablegen("m1.pdf", Pdfs.Bauen([Pdfs.Inhalt(101)], Info("Titel A", "Autor", "Betreff", "k1", "Quelle")));
        var n = _e.Ablegen("m2.pdf", Pdfs.Bauen([Pdfs.Inhalt(201)], Info("Titel B", "Autor", "Anderer", "k1", "Quelle")));
        await _e.Laden(m, n);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        using var doc = E2EUmgebung.Oeffnen(ziel);
        Assert.Equal("", doc.Info.Title);
        Assert.Equal("", doc.Info.Subject);
        Assert.Equal("Autor", doc.Info.Author);
        Assert.Equal("k1", doc.Info.Keywords);
    }

    [Fact]
    public async Task Metadaten_nicht_gespeicherter_Quellen_zaehlen_nicht()
    {
        var m = _e.Ablegen("m1.pdf", Pdfs.Bauen([Pdfs.Inhalt(101)], Info("Titel", "Autor", "B", "k", "Q")));
        var n = _e.Ablegen("m2.pdf", Pdfs.Bauen([Pdfs.Inhalt(201)], Info("Fremd", "Fremd", "F", "f", "F")));
        await _e.Laden(m, n);
        Klick(m, 1);
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        using var doc = E2EUmgebung.Oeffnen(ziel);
        Assert.Equal("Titel", doc.Info.Title);
    }

    [Fact]
    public async Task Quelle_ohne_Metadaten_neben_Quelle_mit_Metadaten_ergibt_leeres_Feld()
    {
        var m = _e.Ablegen("m1.pdf", Pdfs.Bauen([Pdfs.Inhalt(101)], Info("Titel", "Autor", "B", "k", "Q")));
        var n = _e.Ablegen("m2.pdf", Pdfs.Bauen([Pdfs.Inhalt(201)]));
        await _e.Laden(m, n);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        using var doc = E2EUmgebung.Oeffnen(ziel);
        Assert.Equal("", doc.Info.Title);
        Assert.Equal("", doc.Info.Author);
    }

    [Fact]
    public async Task Formularfeld_bleibt_erhalten_Lesezeichen_werden_verworfen()
    {
        var f = _e.Ablegen("form.pdf", FormularPdfs.Bauen("feld1", "Hallo", [0, 0]));
        await _e.Laden(f);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        using var doc = E2EUmgebung.Oeffnen(ziel);
        var felder = doc.Internals.Catalog.Elements.GetDictionary("/AcroForm")!.Elements.GetArray("/Fields")!;
        var feld = Assert.IsType<PdfDictionary>(((PdfSharp.Pdf.Advanced.PdfReference)felder.Elements[0]).Value);
        Assert.Equal("feld1", feld.Elements.GetString("/T"));
        Assert.Equal("Hallo", feld.Elements.GetString("/V"));
        Assert.Null(doc.Internals.Catalog.Elements.GetDictionary("/Outlines"));
        Assert.Equal(2, doc.PageCount);
    }

    [Fact]
    public async Task Formularfeld_ist_in_der_Ausgabe_fuer_PDFium_als_Annotation_vorhanden()
    {
        var f = _e.Ablegen("form.pdf", FormularPdfs.Bauen("feld1", "Hallo", [0]));
        await _e.Laden(f);
        _e.Markierung.AlleMarkieren();
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel);

        // Seite mit Widget gilt nicht als leer (Annotation) und ist renderbar.
        Assert.False(await new PdfiumBlattPruefer(_e.Lesedienst).IstLeerAsync(ziel, 1));
        Assert.Equal(1, await _e.Lesedienst.LeseSeitenzahlAsync(ziel));
    }

    private static Action<PdfDocumentInformation> Info(string titel, string autor, string betreff, string stichwoerter, string ersteller) =>
        i =>
        {
            i.Title = titel;
            i.Author = autor;
            i.Subject = betreff;
            i.Keywords = stichwoerter;
            i.Creator = ersteller;
        };

    [Fact]
    public async Task Ziel_gleich_Quelldatei_wird_auch_mit_Zustimmung_abgelehnt_und_die_Quelle_bleibt_unveraendert()
    {
        await Vorbereiten();
        Klick(_a, 1);
        var vorher = File.ReadAllBytes(_a);
        var anzahl = _e.Sammlung.Anzahl;

        var ergebnis = await _e.Speichern(_a);

        Assert.Equal(SpeicherStatus.Fehlgeschlagen, ergebnis.Status);
        Assert.Equal(vorher, File.ReadAllBytes(_a));
        Assert.Empty(_e.Meldungen.Rueckfragen);
        Assert.Contains(_e.Meldungen.Fehler, f => f.Contains("geladene Quelle"));
        Assert.Equal(anzahl, _e.Sammlung.Anzahl);
        Assert.Equal(1, _e.Sammlung.AnzahlMarkiert);
    }
}
