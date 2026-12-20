using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Dienste;

public sealed class EinstellungenSammelspalteTests : IDisposable
{
    private sealed class TestOrt(string pfad) : IEinstellungenOrt { public string DateiPfad { get; } = pfad; }

    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "pdfarr-sp-" + Guid.NewGuid().ToString("N"));
    private string Pfad => Path.Combine(_ordner, "einstellungen.json");
    private JsonEinstellungenDienst Neu() => new(new TestOrt(Pfad));

    public void Dispose()
    {
        if (Directory.Exists(_ordner)) Directory.Delete(_ordner, true);
    }

    private async Task<Einstellungen> LadenMit(string json)
    {
        Directory.CreateDirectory(_ordner);
        await File.WriteAllTextAsync(Pfad, json);
        return await Neu().LadenAsync();
    }

    [Fact]
    public void Standard_ist_320()
    {
        Assert.Equal(320, Einstellungen.Standard.SammelspalteBreite);
    }

    [Theory]
    [InlineData(100, 240)]
    [InlineData(5000, 800)]
    [InlineData(450, 450)]
    public void Init_begrenzt_auf_240_bis_800(int wert, int erwartet) =>
        Assert.Equal(erwartet, new Einstellungen { SammelspalteBreite = wert }.SammelspalteBreite);

    [Fact]
    public async Task Neustart_merkt_Breite()
    {
        await Neu().SpeichernAsync(new Einstellungen { SammelspalteBreite = 410 });
        Assert.Equal(410, (await Neu().LadenAsync()).SammelspalteBreite);
    }

    [Fact]
    public async Task Fehlendes_Feld_ergibt_320_und_andere_Werte_bleiben()
    {
        var e = await LadenMit("{\"gespeicherteEntfernen\": false, \"zoomProzent\": 150}");
        Assert.Equal(320, e.SammelspalteBreite);
        Assert.False(e.GespeicherteEntfernen);
        Assert.Equal(150, e.ZoomProzent);
    }

    [Theory]
    [InlineData("10", 240)]
    [InlineData("-5", 240)]
    [InlineData("99999", 800)]
    [InlineData("1e30", 800)]
    [InlineData("350.6", 351)]
    [InlineData("\"breit\"", 320)]
    [InlineData("null", 320)]
    public async Task Ungueltige_Breite_wird_begrenzt_oder_Standard(string wert, int erwartet)
    {
        var e = await LadenMit($"{{\"sammelspalteBreite\": {wert}}}");
        Assert.Equal(erwartet, e.SammelspalteBreite);
    }
}
