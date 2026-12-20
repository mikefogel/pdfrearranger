using PdfArranger.App.Logik;
using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class MarkierenPerUiTests
{
    private sealed class KeinLadedienst : ILadedienst
    {
        public Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default) =>
            Task.FromResult(new LadeErgebnis(0, 0, [], []));
    }

    private sealed class Aufbau
    {
        public required MainWindowViewModel Haupt { get; init; }
        public required HauptansichtViewModel Ansicht { get; init; }
        public required FakeMeldungsDienst Meldungen { get; init; }
        public Sammlung Sammlung => Haupt.Sammlung;

        public KachelViewModel Kachel(int index) => Ansicht.Kacheln[index];
    }

    private static Aufbau Erstellen(int blaetter)
    {
        var meldungen = new FakeMeldungsDienst();
        var haupt = new MainWindowViewModel(new KeinLadedienst(), new PdfArranger.App.Dienste.UiMeldungsDienst(), new FakeDateiDialogDienst(),
            new FakeSpeicherDienst(), meldungen);
        var ansicht = new HauptansichtViewModel(haupt.Sammlung, new FakePdfLesedienst().MitPdf("a.pdf", blaetter),
            new FakeEinstellungenDienst());
        haupt.ZustandGeaendert += (_, _) => ansicht.Aktualisieren();
        haupt.Hauptansicht = ansicht;
        for (var i = 1; i <= blaetter; i++)
            haupt.Sammlung.Hinzufuegen(new Blatt("a.pdf", i));
        haupt.SammlungGeaendert();
        return new Aufbau { Haupt = haupt, Ansicht = ansicht, Meldungen = meldungen };
    }

    [Fact]
    public void Klick_markiert_und_zweiter_Klick_hebt_auf_Kachel_zeigt_Nummer()
    {
        var a = Erstellen(3);

        a.Ansicht.KachelAktivieren(a.Kachel(1), KlickModus.Normal);
        Assert.True(a.Kachel(1).IstMarkiert);
        Assert.Equal(1, a.Kachel(1).MarkierungsNummer);
        Assert.Equal(1, a.Haupt.AnzahlMarkiert);

        a.Ansicht.KachelAktivieren(a.Kachel(1), KlickModus.Normal);
        Assert.False(a.Kachel(1).IstMarkiert);
        Assert.Equal(0, a.Haupt.AnzahlMarkiert);
    }

    [Fact]
    public void Strg_Klick_markiert_einzelne_Blaetter_in_Klickreihenfolge()
    {
        var a = Erstellen(4);

        a.Ansicht.KachelAktivieren(a.Kachel(3), KlickModus.Strg);
        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Strg);

        Assert.Equal(1, a.Kachel(3).MarkierungsNummer);
        Assert.Equal(2, a.Kachel(0).MarkierungsNummer);
        Assert.False(a.Kachel(1).IstMarkiert);
    }

    [Fact]
    public void Shift_Klick_mit_Anker_markiert_Bereich_in_Ansichtsreihenfolge()
    {
        var a = Erstellen(5);
        a.Ansicht.KachelAktivieren(a.Kachel(1), KlickModus.Normal);

        a.Ansicht.KachelAktivieren(a.Kachel(3), KlickModus.Shift);

        Assert.Equal(3, a.Haupt.AnzahlMarkiert);
        Assert.True(a.Kachel(1).IstMarkiert && a.Kachel(2).IstMarkiert && a.Kachel(3).IstMarkiert);
        Assert.False(a.Kachel(0).IstMarkiert);
        Assert.Empty(a.Meldungen.Informationen);
    }

    [Fact]
    public void Shift_Klick_ohne_Anker_aendert_nichts_und_zeigt_Hinweis()
    {
        var a = Erstellen(3);

        a.Ansicht.KachelAktivieren(a.Kachel(2), KlickModus.Shift);

        Assert.Equal(0, a.Haupt.AnzahlMarkiert);
        Assert.Equal(["Zuerst ein Blatt markieren"], a.Meldungen.Informationen);
    }

    [Fact]
    public void Shift_Klick_nach_Aufheben_des_Ankers_ist_wirkungslos()
    {
        var a = Erstellen(3);
        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Normal);
        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Normal);

        a.Ansicht.KachelAktivieren(a.Kachel(2), KlickModus.Shift);

        Assert.Equal(0, a.Haupt.AnzahlMarkiert);
        Assert.Single(a.Meldungen.Informationen);
    }

    [Fact]
    public void Markieren_aktualisiert_Zaehler_und_Menues()
    {
        var a = Erstellen(2);
        Assert.False(a.Haupt.MarkierteLoeschenCommand.CanExecute(null));

        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Normal);

        Assert.True(a.Haupt.MarkierteLoeschenCommand.CanExecute(null));
        Assert.Equal("2 Blätter · 1 markiert", a.Haupt.ZaehlerText);
    }

    [Fact]
    public async Task Loeschen_unter_fuenf_Markierten_ohne_Rueckfrage()
    {
        var a = Erstellen(6);
        for (var i = 0; i < 4; i++)
            a.Ansicht.KachelAktivieren(a.Kachel(i), KlickModus.Strg);

        await a.Haupt.MarkierteLoeschenCommand.ExecuteAsync(null);

        Assert.Empty(a.Meldungen.LoeschRueckfragen);
        Assert.Equal(2, a.Haupt.AnzahlBlaetter);
        Assert.Equal(2, a.Ansicht.Kacheln.Count);
    }

    [Fact]
    public async Task Loeschen_ab_fuenf_fragt_nach_und_loescht_bei_Ja()
    {
        var a = Erstellen(6);
        a.Haupt.AlleMarkierenCommand.Execute(null);

        await a.Haupt.MarkierteLoeschenCommand.ExecuteAsync(null);

        Assert.Equal([6], a.Meldungen.LoeschRueckfragen);
        Assert.Equal(0, a.Haupt.AnzahlBlaetter);
        Assert.True(a.Ansicht.IstLeer);
    }

    [Fact]
    public async Task Loeschen_ab_fuenf_bleibt_bei_Nein_unveraendert()
    {
        var a = Erstellen(5);
        a.Meldungen.LoeschenErlauben = false;
        a.Haupt.AlleMarkierenCommand.Execute(null);

        await a.Haupt.MarkierteLoeschenCommand.ExecuteAsync(null);

        Assert.Equal([5], a.Meldungen.LoeschRueckfragen);
        Assert.Equal(5, a.Haupt.AnzahlBlaetter);
        Assert.Equal(5, a.Haupt.AnzahlMarkiert);
    }

    [Fact]
    public void Kontextmenue_Entfernen_loescht_nur_das_angeklickte_Blatt_ohne_Rueckfrage()
    {
        var a = Erstellen(4);
        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Strg);
        a.Ansicht.KachelAktivieren(a.Kachel(1), KlickModus.Strg);

        a.Ansicht.KachelEntfernen(a.Kachel(3));

        Assert.Equal(3, a.Haupt.AnzahlBlaetter);
        Assert.Equal(2, a.Haupt.AnzahlMarkiert);
        Assert.Equal(3, a.Ansicht.Kacheln.Count);
        Assert.Empty(a.Meldungen.LoeschRueckfragen);
        Assert.Equal(["Blatt entfernt"], a.Meldungen.Informationen);
    }

    [Fact]
    public void Kontextmenue_Entfernen_eines_markierten_Blatts_laesst_Nummern_nachruecken()
    {
        var a = Erstellen(3);
        a.Ansicht.KachelAktivieren(a.Kachel(0), KlickModus.Strg);
        a.Ansicht.KachelAktivieren(a.Kachel(1), KlickModus.Strg);
        var zweite = a.Kachel(1);

        a.Ansicht.KachelEntfernen(a.Kachel(0));

        Assert.Equal(1, zweite.MarkierungsNummer);
    }

    [Fact]
    public void Kontextmenue_Drehen_dreht_nur_das_angeklickte_Blatt()
    {
        var a = Erstellen(2);

        a.Ansicht.KachelDrehen(a.Kachel(1), nachLinks: false);

        Assert.Equal(0, a.Kachel(0).DrehungGrad);
        Assert.Equal(90, a.Kachel(1).DrehungGrad);

        a.Ansicht.KachelDrehen(a.Kachel(1), nachLinks: true);
        Assert.Equal(0, a.Kachel(1).DrehungGrad);
    }

    [Fact]
    public void FokusZiel_liefert_Nachbarkachel_der_Richtung()
    {
        var a = Erstellen(6);

        var ziel = a.Ansicht.FokusZiel(a.Kachel(1).Id, 3, RasterRichtung.Runter);

        Assert.Same(a.Kachel(4), ziel);
        Assert.Same(a.Kachel(0), a.Ansicht.FokusZiel(null, 3, RasterRichtung.Rechts));
    }

    [Theory]
    [InlineData(4, 10, 3, RasterRichtung.Rechts, 5)]
    [InlineData(9, 10, 3, RasterRichtung.Rechts, 9)]
    [InlineData(0, 10, 3, RasterRichtung.Links, 0)]
    [InlineData(4, 10, 3, RasterRichtung.Links, 3)]
    [InlineData(4, 10, 3, RasterRichtung.Hoch, 1)]
    [InlineData(1, 10, 3, RasterRichtung.Hoch, 1)]
    [InlineData(4, 10, 3, RasterRichtung.Runter, 7)]
    [InlineData(7, 10, 3, RasterRichtung.Runter, 9)]
    [InlineData(9, 10, 3, RasterRichtung.Runter, 9)]
    [InlineData(5, 7, 3, RasterRichtung.Runter, 6)]
    [InlineData(2, 10, 3, RasterRichtung.Anfang, 0)]
    [InlineData(2, 10, 3, RasterRichtung.Ende, 9)]
    [InlineData(3, 10, 0, RasterRichtung.Runter, 4)]
    [InlineData(-1, 10, 3, RasterRichtung.Runter, 0)]
    public void Raster_Navigation_Ziel(int aktuell, int anzahl, int spalten, RasterRichtung richtung, int erwartet) =>
        Assert.Equal(erwartet, RasterNavigation.Ziel(aktuell, anzahl, spalten, richtung));

    [Fact]
    public void Raster_Navigation_ohne_Kacheln_liefert_null() =>
        Assert.Null(RasterNavigation.Ziel(0, 0, 3, RasterRichtung.Rechts));
}
