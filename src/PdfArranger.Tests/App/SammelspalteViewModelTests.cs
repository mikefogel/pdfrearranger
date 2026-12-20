using PdfArranger.App.Logik;
using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class SammelspalteViewModelTests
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
        public required SammelspalteViewModel Spalte { get; init; }
        public required FakeMeldungsDienst Meldungen { get; init; }
        public required FakeEinstellungenDienst Einstellungen { get; init; }
    }

    private static Aufbau Erstellen(int blaetter)
    {
        var meldungen = new FakeMeldungsDienst();
        var einstellungen = new FakeEinstellungenDienst();
        var haupt = new MainWindowViewModel(new KeinLadedienst(), new PdfArranger.App.Dienste.UiMeldungsDienst(),
            new FakeDateiDialogDienst(), new FakeSpeicherDienst(), meldungen);
        var ansicht = new HauptansichtViewModel(haupt.Sammlung, new FakePdfLesedienst().MitPdf("a.pdf", Math.Max(blaetter, 1)),
            einstellungen);
        haupt.ZustandGeaendert += (_, _) => ansicht.Aktualisieren();
        haupt.Hauptansicht = ansicht;
        var spalte = new SammelspalteViewModel(haupt, ansicht, einstellungen);
        haupt.Sammelspalte = spalte;
        for (var i = 1; i <= blaetter; i++)
            haupt.Sammlung.Hinzufuegen(new Blatt("a.pdf", i));
        haupt.SammlungGeaendert();
        return new Aufbau { Haupt = haupt, Ansicht = ansicht, Spalte = spalte, Meldungen = meldungen, Einstellungen = einstellungen };
    }

    private static int[] Seiten(Aufbau a) => a.Spalte.Eintraege.Select(e => e.Kachel.Blatt.Seitennummer).ToArray();

    [Fact]
    public void Leerzustand_ohne_Blaetter()
    {
        var a = Erstellen(0);
        Assert.True(a.Spalte.IstLeer);
        Assert.Equal("0 von 0 markiert", a.Spalte.ZaehlerText);
        Assert.False(a.Spalte.SpeichernCommand.CanExecute(null));
    }

    [Fact]
    public void Zeilen_folgen_der_Spaltenreihenfolge_und_Zaehler_stimmt()
    {
        var a = Erstellen(4);
        Assert.Equal([1, 2, 3, 4], Seiten(a));
        Assert.Equal("0 von 4 markiert", a.Spalte.ZaehlerText);

        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[2], KlickModus.Normal);

        Assert.Equal([3, 1, 2, 4], Seiten(a));
        Assert.Equal("1 von 4 markiert", a.Spalte.ZaehlerText);
        Assert.Equal(1, a.Spalte.Eintraege[0].Kachel.MarkierungsNummer);
        Assert.False(a.Spalte.IstLeer);
    }

    [Fact]
    public void Klick_auf_markierte_Zeile_hebt_Markierung_auf_und_Blatt_kehrt_zurueck()
    {
        var a = Erstellen(3);
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[2], KlickModus.Normal);
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[0], KlickModus.Normal);

        Assert.Equal([1, 2, 3], Seiten(a));
        Assert.Equal("0 von 3 markiert", a.Spalte.ZaehlerText);
    }

    [Fact]
    public void Abschnittskoepfe_nur_fuer_nicht_leere_Abschnitte()
    {
        var a = Erstellen(3);
        Assert.Equal(SammelspalteAbschnitte.WeitereBlaetter, a.Spalte.Eintraege[0].AbschnittKopf);
        Assert.Null(a.Spalte.Eintraege[1].AbschnittKopf);

        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[1], KlickModus.Normal);

        Assert.Equal(SammelspalteAbschnitte.ZumSpeichern, a.Spalte.Eintraege[0].AbschnittKopf);
        Assert.Equal(SammelspalteAbschnitte.WeitereBlaetter, a.Spalte.Eintraege[1].AbschnittKopf);
        Assert.Null(a.Spalte.Eintraege[2].AbschnittKopf);

        a.Haupt.AlleMarkierenCommand.Execute(null);
        Assert.Equal(SammelspalteAbschnitte.ZumSpeichern, a.Spalte.Eintraege[0].AbschnittKopf);
        Assert.All(a.Spalte.Eintraege.Skip(1), e => Assert.Null(e.AbschnittKopf));
    }

    [Fact]
    public void Abschnittsfunktion_verstreute_Markierung_liefert_keine_Koepfe()
    {
        Assert.All(SammelspalteAbschnitte.Koepfe([true, false, true]), Assert.Null);
        Assert.Empty(SammelspalteAbschnitte.Koepfe([]));
        Assert.Equal([SammelspalteAbschnitte.ZumSpeichern, null, SammelspalteAbschnitte.WeitereBlaetter],
            SammelspalteAbschnitte.Koepfe([true, true, false]));
        Assert.Equal([SammelspalteAbschnitte.ZumSpeichern, null], SammelspalteAbschnitte.Koepfe([true, true]));
        Assert.Equal([SammelspalteAbschnitte.WeitereBlaetter, null], SammelspalteAbschnitte.Koepfe([false, false]));
    }

    [Fact]
    public void Drehen_pro_Zeile_dreht_nur_dieses_Blatt_in_Spalte_und_Hauptansicht()
    {
        var a = Erstellen(2);

        a.Spalte.Eintraege[1].NachRechtsDrehenCommand.Execute(null);

        Assert.Equal(0, a.Ansicht.Kacheln[0].DrehungGrad);
        Assert.Equal(90, a.Ansicht.Kacheln[1].DrehungGrad);
        Assert.Equal(90, a.Spalte.Eintraege[1].Kachel.DrehungGrad);

        a.Spalte.Eintraege[1].NachLinksDrehenCommand.Execute(null);
        Assert.Equal(0, a.Spalte.Eintraege[1].Kachel.DrehungGrad);
    }

    [Fact]
    public void Entfernen_pro_Zeile_entfernt_nur_dieses_Blatt_und_meldet()
    {
        var a = Erstellen(3);

        a.Spalte.Eintraege[1].EntfernenCommand.Execute(null);

        Assert.Equal([1, 3], Seiten(a));
        Assert.Equal(2, a.Ansicht.Kacheln.Count);
        Assert.Contains("Blatt entfernt", a.Meldungen.Informationen);
        Assert.Equal("0 von 2 markiert", a.Spalte.ZaehlerText);
    }

    [Fact]
    public void Entf_loescht_alle_markierten_und_Spalte_folgt()
    {
        var a = Erstellen(3);
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[0], KlickModus.Normal);
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[2], KlickModus.Strg);

        a.Haupt.MarkierteLoeschenCommand.Execute(null);

        Assert.Equal([2], Seiten(a));
    }

    [Fact]
    public void Speichern_ist_ohne_Markierung_deaktiviert_mit_Tooltip()
    {
        var a = Erstellen(2);
        Assert.False(a.Spalte.SpeichernCommand.CanExecute(null));
        Assert.Equal("Zuerst Blätter markieren", a.Spalte.SpeichernTooltip);

        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[0], KlickModus.Normal);

        Assert.True(a.Spalte.SpeichernCommand.CanExecute(null));
        Assert.True(a.Spalte.HatMarkierung);
        Assert.NotEqual("Zuerst Blätter markieren", a.Spalte.SpeichernTooltip);
    }

    [Fact]
    public void Zeilen_teilen_die_Kacheln_der_Hauptansicht()
    {
        var a = Erstellen(2);
        Assert.Same(a.Ansicht.Kacheln[0], a.Spalte.Eintraege[0].Kachel);
    }

    [Fact]
    public async Task Breite_wird_geladen_gemerkt_und_begrenzt()
    {
        var a = Erstellen(0);
        Assert.Equal(320, a.Spalte.Breite);

        await a.Spalte.BreiteMerkenAsync(500.4);
        Assert.Equal(500, a.Spalte.Breite);
        Assert.Equal(500, (await a.Einstellungen.LadenAsync()).SammelspalteBreite);

        await a.Spalte.BreiteMerkenAsync(100);
        Assert.Equal(240, (await a.Einstellungen.LadenAsync()).SammelspalteBreite);

        await a.Spalte.BreiteMerkenAsync(double.NaN);
        Assert.Equal(240, a.Spalte.Breite);

        await a.Einstellungen.SpeichernAsync(new Einstellungen { SammelspalteBreite = 410 });
        await a.Spalte.InitialisierenAsync();
        Assert.Equal(410, a.Spalte.Breite);
    }

    [Fact]
    public void Einfuegen_nach_unten_und_oben_aendert_Reihenfolge()
    {
        var a = Erstellen(4);
        var erstes = a.Spalte.Eintraege[0].Id;

        Assert.True(a.Spalte.BlattEinfuegen(erstes, 3)); // Lücke vor Zeile 3 -> Platz 2
        Assert.Equal([2, 3, 1, 4], Seiten(a));

        Assert.True(a.Spalte.BlattEinfuegen(a.Spalte.Eintraege[3].Id, 0)); // Seite 4 ganz nach vorn
        Assert.Equal([4, 2, 3, 1], Seiten(a));

        Assert.True(a.Spalte.BlattEinfuegen(a.Spalte.Eintraege[0].Id, 4)); // ans Ende
        Assert.Equal([2, 3, 1, 4], Seiten(a));
    }

    [Fact]
    public void Einfuegen_an_gleicher_Position_aendert_nichts()
    {
        var a = Erstellen(3);
        var id = a.Spalte.Eintraege[1].Id;
        Assert.False(a.Spalte.BlattEinfuegen(id, 1));
        Assert.False(a.Spalte.BlattEinfuegen(id, 2));
        Assert.False(a.Spalte.BlattEinfuegen(id, 99));
        Assert.Equal([1, 2, 3], Seiten(a));
    }

    [Fact]
    public void Verschieben_markierter_Blaetter_folgt_Nummern_und_Abschnittskoepfe_werden_neu_bestimmt()
    {
        var a = Erstellen(4);
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[0], KlickModus.Normal); // Seite 1 -> Nr. 1
        a.Spalte.EintragAktivieren(a.Spalte.Eintraege[3], KlickModus.Strg);   // Seite 4 -> Nr. 2
        Assert.Equal([1, 4, 2, 3], Seiten(a));
        Assert.Equal(SammelspalteAbschnitte.ZumSpeichern, a.Spalte.Eintraege[0].AbschnittKopf);

        // Seite 4 (Nr. 2) vor Seite 1: Nummern folgen der Spaltenreihenfolge.
        a.Spalte.BlattEinfuegen(a.Spalte.Eintraege[1].Id, 0);
        Assert.Equal([4, 1, 2, 3], Seiten(a));
        Assert.Equal(1, a.Spalte.Eintraege[0].Kachel.MarkierungsNummer);
        Assert.Equal(2, a.Spalte.Eintraege[1].Kachel.MarkierungsNummer);

        // Markiertes Blatt hinter ein unmarkiertes: verstreut -> keine Köpfe.
        a.Spalte.BlattEinfuegen(a.Spalte.Eintraege[0].Id, 3);
        Assert.Equal([1, 2, 4, 3], Seiten(a));
        Assert.All(a.Spalte.Eintraege, e => Assert.Null(e.AbschnittKopf));
        Assert.Equal("2 von 4 markiert", a.Spalte.ZaehlerText);
    }

    [Fact]
    public void Tastatur_Verschieben_um_eine_Zeile_mit_Grenzen()
    {
        var a = Erstellen(3);
        var id = a.Spalte.Eintraege[1].Id;

        Assert.True(a.Spalte.BlattVerschieben(id, -1));
        Assert.Equal([2, 1, 3], Seiten(a));
        Assert.False(a.Spalte.BlattVerschieben(id, -1)); // schon oben
        Assert.True(a.Spalte.BlattVerschieben(id, 1));
        Assert.True(a.Spalte.BlattVerschieben(id, 1));
        Assert.Equal([1, 3, 2], Seiten(a));
        Assert.False(a.Spalte.BlattVerschieben(id, 1)); // schon unten
        Assert.Equal(id, a.Spalte.Eintraege[2].Id);
    }
}
