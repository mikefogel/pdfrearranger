using System.Diagnostics;
using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.E2E;

/// <summary>Große Datei (prozedural erzeugt) durch die gesamte Kette; Laufzeit begrenzt.</summary>
public sealed class GrosseDateiE2ETests : IDisposable
{
    private const int Seiten = 320;
    private readonly E2EUmgebung _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Datei_mit_320_Seiten_wird_geladen_markiert_gedreht_und_vollstaendig_gespeichert()
    {
        var uhr = Stopwatch.StartNew();
        var pfad = _e.Ablegen("gross.pdf", Pdfs.Bauen(Enumerable.Range(0, Seiten).Select(i => Pdfs.Inhalt(100 + i))));

        var ergebnis = await _e.Laden(pfad);
        _e.Markierung.AlleMarkieren();
        _e.Bearbeitung.MarkierteNachRechtsDrehen();
        var ziel = _e.Pfad("aus.pdf");
        var gespeichert = await _e.Speichern(ziel, entfernen: true);
        uhr.Stop();

        Assert.Equal(Seiten, ergebnis.HinzugefuegteBlaetter);
        Assert.Equal(SpeicherStatus.Gespeichert, gespeichert.Status);
        Assert.Equal(0, _e.Sammlung.Anzahl);
        Assert.Equal(Enumerable.Range(0, Seiten).Select(i => 100 + i), E2EUmgebung.Breiten(ziel));
        Assert.All(E2EUmgebung.Rotationen(ziel), r => Assert.Equal(90, r));
        Assert.Equal(Seiten, await _e.Lesedienst.LeseSeitenzahlAsync(ziel));
        Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(120), $"Laufzeit {uhr.Elapsed}");
    }

    [Fact]
    public async Task Grosse_Datei_nur_teilweise_markiert_speichert_genau_die_Auswahl_in_Spaltenreihenfolge()
    {
        var pfad = _e.Ablegen("gross.pdf", Pdfs.Bauen(Enumerable.Range(0, Seiten).Select(i => Pdfs.Inhalt(100 + i))));
        await _e.Laden(pfad);
        _e.Markierung.Klick(_e.Sammlung.Hauptansicht[319].Id);
        _e.Markierung.Klick(_e.Sammlung.Hauptansicht[0].Id);
        _e.Markierung.Klick(_e.Sammlung.Hauptansicht[160].Id);
        var ziel = _e.Pfad("aus.pdf");

        await _e.Speichern(ziel, entfernen: false);

        Assert.Equal([419, 100, 260], E2EUmgebung.Breiten(ziel));
        Assert.Equal(Seiten, _e.Sammlung.Anzahl);
    }
}
