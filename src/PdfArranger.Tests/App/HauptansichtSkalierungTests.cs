using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class HauptansichtSkalierungTests
{
    private sealed class AufzeichnenderLesedienst : IPdfLesedienst
    {
        private readonly FakePdfLesedienst _innen = new FakePdfLesedienst().MitPdf("a.pdf", 5);
        private readonly List<int> _breiten = [];

        public IReadOnlyList<int> Breiten
        {
            get { lock (_breiten) return _breiten.ToList(); }
        }

        public Task<int> LeseSeitenzahlAsync(string pfad, CancellationToken ct = default) =>
            _innen.LeseSeitenzahlAsync(pfad, ct);

        public Task<Bilddaten> RendereSeiteAsync(string pfad, int seitennummer, int zielbreite, CancellationToken ct = default)
        {
            lock (_breiten) _breiten.Add(zielbreite);
            return _innen.RendereSeiteAsync(pfad, seitennummer, zielbreite, ct);
        }
    }

    private static (HauptansichtViewModel Vm, AufzeichnenderLesedienst Dienst) Erstellen()
    {
        var sammlung = new Sammlung();
        sammlung.Hinzufuegen(new Blatt("a.pdf", 1));
        var dienst = new AufzeichnenderLesedienst();
        var vm = new HauptansichtViewModel(sammlung, dienst, new FakeEinstellungenDienst());
        return (vm, dienst);
    }

    private static async Task WarteAufVorschauAsync(KachelViewModel kachel, int breite)
    {
        for (var i = 0; i < 200 && kachel.Vorschau?.Breite != breite; i++)
            await Task.Delay(10);
        Assert.Equal(breite, kachel.Vorschau?.Breite);
    }

    [Theory]
    [InlineData(1.0, 150)]
    [InlineData(1.5, 225)]
    [InlineData(2.0, 300)]
    public async Task Zielbreite_beruecksichtigt_den_Skalierungsfaktor(double faktor, int erwartet)
    {
        var (vm, dienst) = Erstellen();
        vm.SkalierungSetzen(faktor);
        vm.Aktualisieren();

        await WarteAufVorschauAsync(vm.Kacheln[0], erwartet);
        Assert.Equal(erwartet, dienst.Breiten[^1]);
        Assert.Equal(150, vm.Kacheln[0].Breite); // Kachelgröße in dp bleibt
    }

    [Fact]
    public async Task Zielbreite_ist_nach_oben_begrenzt()
    {
        var (vm, dienst) = Erstellen();
        vm.ZoomSetzen(300); // 450 dp
        vm.SkalierungSetzen(8.0); // 3600 px ohne Grenze
        vm.Aktualisieren();

        await WarteAufVorschauAsync(vm.Kacheln[0], HauptansichtViewModel.MaxRenderBreite);
        Assert.All(dienst.Breiten, b => Assert.True(b <= HauptansichtViewModel.MaxRenderBreite));
    }

    [Fact]
    public async Task Faktoraenderung_leert_den_Cache_und_rendert_neu()
    {
        var (vm, dienst) = Erstellen();
        vm.Aktualisieren();
        await WarteAufVorschauAsync(vm.Kacheln[0], 150);
        var anzahl = dienst.Breiten.Count;

        vm.Aktualisieren(); // aus dem Cache, kein neuer Aufruf
        Assert.Equal(anzahl, dienst.Breiten.Count);

        vm.SkalierungSetzen(2.0);
        await WarteAufVorschauAsync(vm.Kacheln[0], 300);
        Assert.Equal(anzahl + 1, dienst.Breiten.Count);
    }

    [Fact]
    public void Ungueltiger_Faktor_wird_ignoriert()
    {
        var (vm, _) = Erstellen();
        vm.SkalierungSetzen(0);
        vm.SkalierungSetzen(double.NaN);
        vm.SkalierungSetzen(-1);
        Assert.Equal(1.0, vm.Skalierung);
    }
}
