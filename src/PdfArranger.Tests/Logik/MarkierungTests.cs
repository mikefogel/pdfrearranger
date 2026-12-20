using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.Logik;

public class MarkierungTests
{
    private readonly Sammlung _sammlung = new();
    private readonly Markierung _markierung;
    private readonly List<Blatt> _b = [];

    public MarkierungTests()
    {
        for (var i = 1; i <= 6; i++)
        {
            var blatt = new Blatt("a.pdf", i);
            _b.Add(blatt);
            _sammlung.Hinzufuegen(blatt);
        }
        _markierung = new Markierung(_sammlung);
    }

    private int? Nr(int i) => _sammlung.MarkierungsNummer(_b[i].Id);

    [Fact]
    public void Klick_markiert_und_erneuter_Klick_hebt_auf()
    {
        _markierung.Klick(_b[2].Id);
        Assert.Equal(1, Nr(2));
        _markierung.Klick(_b[2].Id);
        Assert.Null(Nr(2));
    }

    [Fact]
    public void Nummern_folgen_Spaltenreihenfolge_und_ruecken_nach()
    {
        _markierung.Klick(_b[1].Id);
        _markierung.Klick(_b[3].Id);
        _markierung.Klick(_b[5].Id);
        Assert.Equal([1, 2, 3], new[] { Nr(1), Nr(3), Nr(5) }.Select(n => n!.Value));

        _markierung.Klick(_b[1].Id);
        Assert.Equal(1, Nr(3));
        Assert.Equal(2, Nr(5));
    }

    [Fact]
    public void AlleMarkieren_nummeriert_in_Ansichtsreihenfolge()
    {
        _markierung.AlleMarkieren();
        for (var i = 0; i < 6; i++)
            Assert.Equal(i + 1, Nr(i));
    }

    [Fact]
    public void MarkierungAufheben_loescht_alle_und_den_Anker()
    {
        _markierung.AlleMarkieren();
        _markierung.MarkierungAufheben();
        Assert.Equal(0, _sammlung.AnzahlMarkiert);
        Assert.False(_markierung.HatAnker);
    }

    [Fact]
    public void ShiftKlick_ohne_Anker_ist_wirkungslos()
    {
        Assert.False(_markierung.ShiftKlick(_b[3].Id));
        Assert.Equal(0, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public void ShiftKlick_markiert_Bereich_vom_Anker_vorwaerts()
    {
        _markierung.Klick(_b[1].Id);
        Assert.True(_markierung.ShiftKlick(_b[4].Id));
        Assert.Equal([1, 2, 3, 4], new[] { Nr(1), Nr(2), Nr(3), Nr(4) }.Select(n => n!.Value));
        Assert.Null(Nr(0));
        Assert.Null(Nr(5));
    }

    [Fact]
    public void ShiftKlick_markiert_Bereich_rueckwaerts_nummeriert_in_Ansichtsreihenfolge()
    {
        _markierung.Klick(_b[4].Id);
        _markierung.ShiftKlick(_b[2].Id);
        Assert.Equal(1, Nr(2));
        Assert.Equal(2, Nr(3));
        Assert.Equal(3, Nr(4));
    }

    [Fact]
    public void ShiftKlick_macht_angeklicktes_Blatt_zum_Anker()
    {
        _markierung.Klick(_b[1].Id);
        _markierung.ShiftKlick(_b[2].Id);
        Assert.Equal(_b[2].Id, _markierung.Anker);
        _markierung.ShiftKlick(_b[4].Id);
        Assert.Equal(4, _sammlung.AnzahlMarkiert);
        Assert.Equal(3, Nr(3));
    }

    [Fact]
    public void Ist_das_zuletzt_markierte_Blatt_entmarkiert_gibt_es_keinen_Anker()
    {
        _markierung.Klick(_b[1].Id);
        _markierung.Klick(_b[3].Id);
        _markierung.Klick(_b[3].Id);
        Assert.False(_markierung.HatAnker);
        Assert.False(_markierung.ShiftKlick(_b[5].Id));
        Assert.Equal(1, _sammlung.AnzahlMarkiert);
    }

    [Fact]
    public void StrgKlick_markiert_und_entmarkiert_einzeln_ohne_andere_zu_beruehren()
    {
        _markierung.StrgKlick(_b[0].Id);
        _markierung.StrgKlick(_b[4].Id);
        Assert.Equal(1, Nr(0));
        Assert.Equal(2, Nr(4));
        Assert.Null(Nr(2));
        _markierung.StrgKlick(_b[0].Id);
        Assert.Equal(1, Nr(4));
    }

    [Fact]
    public void Klick_auf_unbekanntes_Blatt_wirft()
    {
        Assert.Throws<KeyNotFoundException>(() => _markierung.Klick(BlattId.Neu()));
    }
}
