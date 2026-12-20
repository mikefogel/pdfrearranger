using PdfArranger.App.Views;

namespace PdfArranger.Tests.App;

public class SkalierungsAboTests
{
    private sealed class Quelle(double faktor) : ISkalierungsQuelle
    {
        public double Faktor { get; set; } = faktor;
        public event EventHandler? Geaendert;
        public void Melden() => Geaendert?.Invoke(this, EventArgs.Empty);
    }

    [Fact]
    public void Anmelden_UebernimmtInitialwert()
    {
        var werte = new List<double>();
        using var abo = new SkalierungsAbo(werte.Add);
        abo.Anmelden(new Quelle(1.5));
        Assert.Equal([1.5], werte);
    }

    [Fact]
    public void Aenderung_WirdWeitergereicht()
    {
        var werte = new List<double>();
        var quelle = new Quelle(1.0);
        using var abo = new SkalierungsAbo(werte.Add);
        abo.Anmelden(quelle);
        quelle.Faktor = 2.0;
        quelle.Melden();
        Assert.Equal([1.0, 2.0], werte);
    }

    [Fact]
    public void NachAbmelden_KeineWeitergabe()
    {
        var werte = new List<double>();
        var quelle = new Quelle(1.0);
        var abo = new SkalierungsAbo(werte.Add);
        abo.Anmelden(quelle);
        abo.Abmelden();
        quelle.Faktor = 3.0;
        quelle.Melden();
        abo.Weiterreichen();
        Assert.Equal([1.0], werte);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void UngueltigeWerte_WerdenIgnoriert(double faktor)
    {
        var werte = new List<double>();
        using var abo = new SkalierungsAbo(werte.Add);
        abo.Anmelden(new Quelle(faktor));
        Assert.Empty(werte);
    }

    [Fact]
    public void Weiterreichen_ReichtAktuellenWertErneutWeiter()
    {
        var werte = new List<double>();
        using var abo = new SkalierungsAbo(werte.Add);
        abo.Anmelden(new Quelle(2.0));
        abo.Weiterreichen();
        Assert.Equal([2.0, 2.0], werte);
    }
}
