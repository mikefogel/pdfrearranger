namespace PdfArranger.Tests.E2E;

/// <summary>spec/hauptansicht.md und spec/sammelspalte.md auf geladenen echten Blättern; Ergebnis über die Ausgabedatei.</summary>
public sealed class MarkierenSpalteE2ETests : IDisposable
{
    private readonly E2EUmgebung _e = new();
    private string _a = "";

    public void Dispose() => _e.Dispose();

    /// <summary>Lädt a.pdf mit 5 Seiten (Kennungen 101..105).</summary>
    private async Task Vorbereiten()
    {
        _a = _e.Ablegen("a.pdf", Pdfs.Mit(101, 102, 103, 104, 105));
        await _e.Laden(_a);
    }

    private void Klick(int seite) => _e.Markierung.Klick(_e.Blatt(_a, seite).Id);

    private int?[] Nummern() => _e.Sammlung.Blaetter.Select(b => _e.Sammlung.MarkierungsNummer(b.Id)).ToArray();

    [Fact]
    public async Task Markierungsnummern_folgen_der_Reihenfolge_des_Markierens()
    {
        await Vorbereiten();

        Klick(4);
        Klick(2);
        Klick(5);

        Assert.Equal(1, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 4).Id));
        Assert.Equal(2, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 2).Id));
        Assert.Equal(3, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 5).Id));
        Assert.Null(_e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 1).Id));
    }

    [Fact]
    public async Task Markierte_Bloecke_stehen_in_der_Spalte_oben_Rest_in_Ladereihenfolge()
    {
        await Vorbereiten();

        Klick(4);
        Klick(2);

        Assert.Equal([4, 2, 1, 3, 5], _e.Sammlung.Blaetter.Select(b => b.Seitennummer));
        Assert.Equal([1, 2, 3, 4, 5], _e.Sammlung.Hauptansicht.Select(b => b.Seitennummer));
    }

    [Fact]
    public async Task Aufheben_laesst_Nummern_nachruecken_und_Blatt_kehrt_an_Ladeposition_zurueck()
    {
        await Vorbereiten();
        Klick(4);
        Klick(2);
        Klick(5);

        Klick(4);

        Assert.Equal([2, 5, 1, 3, 4], _e.Sammlung.Blaetter.Select(b => b.Seitennummer));
        Assert.Equal(1, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 2).Id));
        Assert.Equal(2, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 5).Id));
    }

    [Fact]
    public async Task Manuelles_Verschieben_aendert_Spaltenreihenfolge_und_Nummern_folgen()
    {
        await Vorbereiten();
        Klick(1);
        Klick(2);
        Klick(3);

        _e.Sammlung.Verschieben(_e.Blatt(_a, 3).Id, 0);

        Assert.Equal([3, 1, 2], _e.Sammlung.MarkierteBlaetter.Select(b => b.Seitennummer));
        Assert.Equal(1, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 3).Id));
        Assert.Equal(2, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 1).Id));
        Assert.Equal(3, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 2).Id));
    }

    [Fact]
    public async Task Alle_markieren_nummeriert_in_Reihenfolge_der_Hauptansicht()
    {
        await Vorbereiten();

        _e.Markierung.AlleMarkieren();

        Assert.Equal([1, 2, 3, 4, 5], Nummern().Select(n => n!.Value));
        Assert.Equal([1, 2, 3, 4, 5], _e.Sammlung.MarkierteBlaetter.Select(b => b.Seitennummer));
    }

    [Fact]
    public async Task Markierung_aufheben_loescht_alle_Markierungen_und_stellt_Ladereihenfolge_her()
    {
        await Vorbereiten();
        Klick(5);
        Klick(3);

        _e.Markierung.MarkierungAufheben();

        Assert.Equal(0, _e.Sammlung.AnzahlMarkiert);
        Assert.Equal([1, 2, 3, 4, 5], _e.Sammlung.Blaetter.Select(b => b.Seitennummer));
    }

    [Fact]
    public async Task ShiftKlick_markiert_Bereich_vom_Anker_und_ohne_Anker_ohne_Wirkung()
    {
        await Vorbereiten();

        var ohneAnker = _e.Markierung.ShiftKlick(_e.Blatt(_a, 3).Id);
        Assert.False(ohneAnker);
        Assert.Equal(0, _e.Sammlung.AnzahlMarkiert);

        Klick(2);
        _e.Markierung.ShiftKlick(_e.Blatt(_a, 4).Id);

        Assert.Equal([2, 3, 4], _e.Sammlung.MarkierteBlaetter.Select(b => b.Seitennummer));
    }

    [Fact]
    public async Task Entf_loescht_alle_markierten_Rechtsklick_nur_das_angeklickte()
    {
        await Vorbereiten();
        Klick(1);
        Klick(3);

        Assert.True(_e.Bearbeitung.Entfernen(_e.Blatt(_a, 5).Id));
        Assert.Equal(2, _e.Sammlung.AnzahlMarkiert);
        Assert.Equal(2, _e.Bearbeitung.MarkierteLoeschen());

        Assert.Equal([2, 4], _e.Sammlung.Blaetter.Select(b => b.Seitennummer));
        Assert.Equal(0, _e.Sammlung.AnzahlMarkiert);
    }

    [Fact]
    public async Task Geloeschtes_Blatt_erscheint_nicht_in_der_Ausgabe_und_Nummern_ruecken_nach()
    {
        await Vorbereiten();
        _e.Markierung.AlleMarkieren();
        _e.Bearbeitung.Entfernen(_e.Blatt(_a, 2).Id);
        Assert.Equal(3, _e.Sammlung.MarkierungsNummer(_e.Blatt(_a, 4).Id));

        var ziel = _e.Pfad("aus.pdf");
        await _e.Speichern(ziel);

        Assert.Equal([101, 103, 104, 105], E2EUmgebung.Breiten(ziel));
    }

    [Fact]
    public async Task Drehen_der_markierten_wirkt_nur_auf_markierte()
    {
        await Vorbereiten();
        Klick(2);
        Klick(4);

        _e.Bearbeitung.MarkierteNachRechtsDrehen();
        _e.Bearbeitung.NachLinksDrehen(_e.Blatt(_a, 1).Id);

        Assert.Equal([270, 90, 0, 90, 0], _e.Sammlung.Hauptansicht.Select(b => b.Drehung.Grad));
    }
}
