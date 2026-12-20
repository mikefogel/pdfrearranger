using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Dienste;

public sealed class JsonEinstellungenDienstTests : IDisposable
{
    private sealed class TestOrt(string pfad) : IEinstellungenOrt { public string DateiPfad { get; } = pfad; }

    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "pdfarr-" + Guid.NewGuid().ToString("N"));
    private string Pfad => Path.Combine(_ordner, "unter", "einstellungen.json");
    private JsonEinstellungenDienst Neu() => new(new TestOrt(Pfad));

    public void Dispose()
    {
        if (Directory.Exists(_ordner)) Directory.Delete(_ordner, true);
    }

    [Fact]
    public async Task Erststart_liefert_Standard_mit_Entfernen_an()
    {
        var e = await Neu().LadenAsync();
        Assert.True(e.GespeicherteEntfernen);
        Assert.Equal(100, e.ZoomProzent);
    }

    [Fact]
    public async Task Neustart_merkt_Werte()
    {
        await Neu().SpeichernAsync(new Einstellungen { GespeicherteEntfernen = false, ZoomProzent = 175 });
        var e = await Neu().LadenAsync();
        Assert.False(e.GespeicherteEntfernen);
        Assert.Equal(175, e.ZoomProzent);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(Pfad)!, "*.tmp"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ kaputt")]
    [InlineData("[1,2]")]
    public async Task Leere_oder_defekte_Datei_liefert_Standard(string inhalt)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pfad)!);
        await File.WriteAllTextAsync(Pfad, inhalt);
        Assert.Equal(Einstellungen.Standard, await Neu().LadenAsync());
    }

    [Theory]
    [InlineData(30)]
    [InlineData(0)]
    [InlineData(325)]
    [InlineData(-25)]
    public async Task Ungueltiger_Zoom_wird_Standard_andere_Werte_bleiben(int zoom)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pfad)!);
        await File.WriteAllTextAsync(Pfad, $"{{\"gespeicherteEntfernen\": false, \"zoomProzent\": {zoom}}}");
        var e = await Neu().LadenAsync();
        Assert.Equal(100, e.ZoomProzent);
        Assert.False(e.GespeicherteEntfernen);
    }

    [Fact]
    public async Task Falsche_Typen_werden_auf_Standard_gesetzt()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Pfad)!);
        await File.WriteAllTextAsync(Pfad, "{\"gespeicherteEntfernen\": \"ja\", \"zoomProzent\": \"150\"}");
        Assert.Equal(Einstellungen.Standard, await Neu().LadenAsync());
    }
}
