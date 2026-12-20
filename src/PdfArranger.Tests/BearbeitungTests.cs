using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests;

public class BearbeitungTests
{
    private readonly Sammlung _s = new();
    private readonly Markierung _m;
    private readonly Bearbeitung _b;
    private readonly Blatt[] _bl;

    public BearbeitungTests()
    {
        _m = new Markierung(_s);
        _b = new Bearbeitung(_s);
        _bl = Enumerable.Range(1, 4).Select(i => new Blatt("a.pdf", i)).ToArray();
        foreach (var b in _bl) _s.Hinzufuegen(b);
    }

    [Fact]
    public void Drehen_rechts_und_links_modulo_360_behaelt_Id_und_Position()
    {
        _b.NachRechtsDrehen(_bl[1].Id);
        Assert.Equal(90, _s.Blaetter[1].Drehung.Grad);
        Assert.Equal(_bl[1].Id, _s.Blaetter[1].Id);
        _b.NachLinksDrehen(_bl[1].Id);
        _b.NachLinksDrehen(_bl[1].Id);
        Assert.Equal(270, _s.Blaetter[1].Drehung.Grad);
    }

    [Fact]
    public void Drehen_aendert_Markierung_nicht()
    {
        _m.Klick(_bl[1].Id);
        _b.NachRechtsDrehen(_bl[1].Id);
        Assert.True(_s.IstMarkiert(_bl[1].Id));
        Assert.Equal(1, _s.MarkierungsNummer(_bl[1].Id));
    }

    [Fact]
    public void Markierte_drehen_nur_markierte()
    {
        _m.Klick(_bl[0].Id);
        _m.Klick(_bl[2].Id);
        _b.MarkierteNachRechtsDrehen();
        Assert.Equal([90, 90, 0, 0], _s.Blaetter.Select(b => b.Drehung.Grad)); // markierte stehen in der Spalte oben
        _b.MarkierteNachLinksDrehen();
        Assert.All(_s.Blaetter, b => Assert.Equal(0, b.Drehung.Grad));
    }

    [Fact]
    public void Drehen_unbekanntes_Blatt_wirft()
    {
        Assert.Throws<KeyNotFoundException>(() => _b.NachLinksDrehen(BlattId.Neu()));
    }

    [Fact]
    public void Entf_loescht_alle_markierten_und_Nummern_ruecken_nach()
    {
        _m.Klick(_bl[0].Id);
        _m.Klick(_bl[1].Id);
        _m.Klick(_bl[3].Id);
        Assert.Equal(3, _s.MarkierungsNummer(_bl[3].Id));
        Assert.Equal(1, _b.Entfernen(_bl[0].Id) ? 1 : 0);
        Assert.Equal(2, _s.MarkierungsNummer(_bl[3].Id));
        Assert.Equal(2, _b.MarkierteLoeschen());
        Assert.Equal([_bl[2].Id], _s.Blaetter.Select(b => b.Id));
        Assert.Equal(0, _s.AnzahlMarkiert);
    }

    [Fact]
    public void Entfernen_loescht_nur_angeklicktes_unabhaengig_von_Markierung()
    {
        _m.Klick(_bl[0].Id);
        Assert.True(_b.Entfernen(_bl[2].Id));
        Assert.Equal(3, _s.Anzahl);
        Assert.True(_s.IstMarkiert(_bl[0].Id));
        Assert.False(_b.Entfernen(_bl[2].Id));
    }

    [Fact]
    public void Entfernen_markiertes_Blatt_entfernt_Markierung_und_Nummern_ruecken_nach()
    {
        _m.Klick(_bl[0].Id);
        _m.Klick(_bl[1].Id);
        _b.Entfernen(_bl[0].Id);
        Assert.Equal(1, _s.MarkierungsNummer(_bl[1].Id));
        Assert.Equal(1, _s.AnzahlMarkiert);
    }

    [Fact]
    public void Anker_wird_ungueltig_wenn_sein_Blatt_geloescht_wird()
    {
        _m.Klick(_bl[1].Id);
        Assert.True(_m.HatAnker);
        _b.Entfernen(_bl[1].Id);
        Assert.False(_m.HatAnker);
        Assert.False(_m.ShiftKlick(_bl[3].Id));
    }

    [Fact]
    public void Anker_bleibt_bei_Loeschen_anderer_Blaetter()
    {
        _m.Klick(_bl[1].Id);
        _b.Entfernen(_bl[3].Id);
        Assert.True(_m.HatAnker);
    }

    [Fact]
    public void Loeschen_ohne_Markierung_tut_nichts()
    {
        Assert.Equal(0, _b.MarkierteLoeschen());
        Assert.Equal(4, _s.Anzahl);
    }
}
