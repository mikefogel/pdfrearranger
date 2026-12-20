using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.Modell;

public class DrehungTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 90)]
    [InlineData(360, 0)]
    [InlineData(-90, 270)]
    [InlineData(450, 90)]
    public void AusGrad_normalisiert(int eingabe, int erwartet) =>
        Assert.Equal(erwartet, Drehung.AusGrad(eingabe).Grad);

    [Fact]
    public void AusGrad_lehnt_Nicht_Vielfache_von_90_ab() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Drehung.AusGrad(45));

    [Fact]
    public void Links_und_Rechts_gehen_modulo_360()
    {
        Assert.Equal(270, Drehung.Keine.NachLinks().Grad);
        Assert.Equal(0, Drehung.AusGrad(270).NachRechts().Grad);
    }

    [Fact]
    public void Gleichheit_nach_Wert_und_Addition()
    {
        Assert.Equal(Drehung.AusGrad(90), Drehung.Keine.NachRechts());
        Assert.Equal(Drehung.AusGrad(0), Drehung.AusGrad(270).Addiere(Drehung.AusGrad(90)));
        Assert.Equal(Drehung.Keine, default);
    }
}

public class BlattTests
{
    [Fact]
    public void Konstruktion_setzt_Werte_und_vergibt_Id()
    {
        var blatt = new Blatt("a.pdf", 3);
        Assert.Equal("a.pdf", blatt.Quelldatei);
        Assert.Equal(3, blatt.Seitennummer);
        Assert.Equal(Drehung.Keine, blatt.Drehung);
        Assert.NotEqual(Guid.Empty, blatt.Id.Wert);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("  ", 1)]
    [InlineData("a.pdf", 0)]
    [InlineData("a.pdf", -1)]
    public void Ungueltige_Werte_werden_abgelehnt(string datei, int seite) =>
        Assert.ThrowsAny<ArgumentException>(() => new Blatt(datei, seite));

    [Fact]
    public void Gleiche_Quellseite_zweimal_geladen_ergibt_verschiedene_Blaetter() =>
        Assert.NotEqual(new Blatt("a.pdf", 1), new Blatt("a.pdf", 1));

    [Fact]
    public void Gleichheit_bei_gleicher_Id_und_gleichen_Werten()
    {
        var id = BlattId.Neu();
        Assert.Equal(new Blatt("a.pdf", 1, id: id), new Blatt("a.pdf", 1, id: id));
        Assert.Equal(new Blatt("a.pdf", 1, id: id).GetHashCode(), new Blatt("a.pdf", 1, id: id).GetHashCode());
    }

    [Fact]
    public void Drehen_liefert_neues_Blatt_mit_gleicher_Id_und_laesst_Original_unveraendert()
    {
        var original = new Blatt("a.pdf", 2);
        var gedreht = original.NachRechtsGedreht();
        Assert.Equal(original.Id, gedreht.Id);
        Assert.Equal(90, gedreht.Drehung.Grad);
        Assert.Equal(0, original.Drehung.Grad);
        Assert.NotEqual(original, gedreht);
    }
}

public class SammlungTests
{
    private static (Sammlung Sammlung, Blatt A, Blatt B, Blatt C) Beispiel()
    {
        var s = new Sammlung();
        var a = new Blatt("a.pdf", 1);
        var b = new Blatt("a.pdf", 2);
        var c = new Blatt("b.pdf", 1);
        s.Hinzufuegen(a); s.Hinzufuegen(b); s.Hinzufuegen(c);
        return (s, a, b, c);
    }

    [Fact]
    public void Neue_Sammlung_ist_leer()
    {
        var s = new Sammlung();
        Assert.Empty(s.Blaetter);
        Assert.Equal(0, s.AnzahlMarkiert);
    }

    [Fact]
    public void Hinzufuegen_haengt_hinten_an_und_unmarkiert()
    {
        var (s, a, b, c) = Beispiel();
        Assert.Equal([a, b, c], s.Blaetter);
        Assert.False(s.IstMarkiert(a.Id));
    }

    [Fact]
    public void Doppelte_Id_wird_abgelehnt()
    {
        var (s, a, _, _) = Beispiel();
        Assert.Throws<InvalidOperationException>(() => s.Hinzufuegen(a));
    }

    [Fact]
    public void Markieren_unbekannten_Blatts_wird_abgelehnt() =>
        Assert.Throws<KeyNotFoundException>(() => new Sammlung().Markieren(BlattId.Neu()));

    [Fact]
    public void Markierungsnummer_ist_Position_unter_Markierten_in_Spaltenreihenfolge()
    {
        var (s, a, b, c) = Beispiel();
        s.Markieren(c.Id);
        s.Markieren(a.Id);
        Assert.Equal(1, s.MarkierungsNummer(c.Id));
        Assert.Equal(2, s.MarkierungsNummer(a.Id));
        Assert.Null(s.MarkierungsNummer(b.Id));
        Assert.Equal([c, a], s.MarkierteBlaetter);
    }

    [Fact]
    public void Aufheben_laesst_Nummern_nachruecken()
    {
        var (s, a, b, c) = Beispiel();
        s.Markieren(a.Id); s.Markieren(b.Id); s.Markieren(c.Id);
        s.MarkierungAufheben(a.Id);
        Assert.Equal(1, s.MarkierungsNummer(b.Id));
        Assert.Equal(2, s.MarkierungsNummer(c.Id));
        s.AlleMarkierungenAufheben();
        Assert.Equal(0, s.AnzahlMarkiert);
    }
}
