using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.Logik;

public class SpaltenreihenfolgeTests
{
    private readonly Sammlung _sammlung = new();
    private readonly Markierung _markierung;
    private readonly List<Blatt> _b = [];

    public SpaltenreihenfolgeTests()
    {
        for (var i = 0; i < 6; i++)
        {
            var blatt = new Blatt("a.pdf", i + 1);
            _b.Add(blatt);
            _sammlung.Hinzufuegen(blatt);
        }
        _markierung = new Markierung(_sammlung);
    }

    private int[] Spalte() => _sammlung.Blaetter.Select(b => _b.IndexOf(b)).ToArray();

    [Fact]
    public void Markieren_schiebt_Blatt_ans_Ende_des_markierten_Blocks()
    {
        _markierung.Klick(_b[3].Id);
        Assert.Equal([3, 0, 1, 2, 4, 5], Spalte());
        _markierung.Klick(_b[1].Id);
        Assert.Equal([3, 1, 0, 2, 4, 5], Spalte());
        Assert.Equal(1, _sammlung.MarkierungsNummer(_b[3].Id));
        Assert.Equal(2, _sammlung.MarkierungsNummer(_b[1].Id));
    }

    [Fact]
    public void Aufheben_bringt_Blatt_an_Ladeposition_unter_den_Unmarkierten_zurueck()
    {
        _markierung.Klick(_b[3].Id);
        _markierung.Klick(_b[1].Id);
        _markierung.Klick(_b[3].Id);
        Assert.Equal([1, 0, 2, 3, 4, 5], Spalte());
        _markierung.Klick(_b[1].Id);
        Assert.Equal([0, 1, 2, 3, 4, 5], Spalte());
    }

    [Fact]
    public void Aufheben_des_letzten_Blatts_geht_ans_Ende_wenn_kein_spaeteres_unmarkiert()
    {
        _markierung.Klick(_b[5].Id);
        _markierung.Klick(_b[5].Id);
        Assert.Equal([0, 1, 2, 3, 4, 5], Spalte());
    }

    [Fact]
    public void Manuelles_Verschieben_ueberschreibt_Reihenfolge_und_Nummern_folgen()
    {
        _markierung.Klick(_b[0].Id);
        _markierung.Klick(_b[1].Id);
        _sammlung.Verschieben(_b[0].Id, 3);
        Assert.Equal([1, 2, 3, 0, 4, 5], Spalte());
        Assert.Equal(1, _sammlung.MarkierungsNummer(_b[1].Id));
        Assert.Equal(2, _sammlung.MarkierungsNummer(_b[0].Id));
        Assert.Equal([_b[1], _b[0]], _sammlung.MarkierteBlaetter);
    }

    [Fact]
    public void Verschieben_ungueltiger_Index_wirft()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _sammlung.Verschieben(_b[0].Id, 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => _sammlung.Verschieben(_b[0].Id, -1));
    }

    [Fact]
    public void Shift_Bereich_bezieht_sich_auf_Hauptansicht_nicht_auf_Spalte()
    {
        _markierung.Klick(_b[1].Id);          // Spalte: 1 0 2 3 4 5
        _markierung.ShiftKlick(_b[3].Id);     // Hauptansicht-Bereich 1..3
        Assert.Equal([1, 2, 3], _sammlung.MarkierteBlaetter.Select(b => _b.IndexOf(b)).ToArray());
        Assert.Equal([1, 2, 3, 0, 4, 5], Spalte());
    }

    [Fact]
    public void Alle_markieren_nimmt_Hauptansicht_Reihenfolge_trotz_abweichender_Spalte()
    {
        _sammlung.Verschieben(_b[5].Id, 0);
        _markierung.AlleMarkieren();
        Assert.Equal([0, 1, 2, 3, 4, 5], Spalte());
        Assert.Equal(6, _sammlung.MarkierungsNummer(_b[5].Id));
    }

    [Fact]
    public void Alle_markieren_laesst_bereits_markierte_vorn()
    {
        _markierung.Klick(_b[4].Id);
        _markierung.AlleMarkieren();
        Assert.Equal([4, 0, 1, 2, 3, 5], Spalte());
    }

    [Fact]
    public void Markierung_aufheben_stellt_Ladereihenfolge_wieder_her()
    {
        _markierung.Klick(_b[4].Id);
        _markierung.Klick(_b[2].Id);
        _markierung.MarkierungAufheben();
        Assert.Equal([0, 1, 2, 3, 4, 5], Spalte());
    }

    [Fact]
    public void Hauptansicht_bleibt_in_Ladereihenfolge()
    {
        _markierung.Klick(_b[4].Id);
        _sammlung.Verschieben(_b[0].Id, 5);
        Assert.Equal(_b, _sammlung.Hauptansicht);
        Assert.Equal(4, _sammlung.HauptansichtIndexVon(_b[4].Id));
    }

    [Fact]
    public void Nachgeladene_Blaetter_stehen_hinten_in_Spalte_und_Hauptansicht()
    {
        _markierung.Klick(_b[2].Id);
        var neu = new Blatt("b.pdf", 1);
        _sammlung.Hinzufuegen(neu);
        Assert.Same(neu, _sammlung.Blaetter[^1]);
        Assert.Same(neu, _sammlung.Hauptansicht[^1]);
    }
}
