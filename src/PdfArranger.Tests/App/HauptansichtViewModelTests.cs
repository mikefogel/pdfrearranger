using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class HauptansichtViewModelTests
{
    private sealed class ZaehlenderLesedienst : IPdfLesedienst
    {
        public int Aufrufe;
        public Task<int> LeseSeitenzahlAsync(string pfad, CancellationToken ct = default) => Task.FromResult(10);

        public Task<Bilddaten> RendereSeiteAsync(string pfad, int seitennummer, int zielbreite, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Aufrufe);
            return Task.FromResult(new Bilddaten(zielbreite, 2, new byte[zielbreite * 2 * 4]));
        }
    }

    private static (HauptansichtViewModel Vm, Sammlung Sammlung, FakeEinstellungenDienst Einstellungen) Erstellen(
        IPdfLesedienst? lese = null)
    {
        var sammlung = new Sammlung();
        var einstellungen = new FakeEinstellungenDienst();
        var vm = new HauptansichtViewModel(sammlung, lese ?? new FakePdfLesedienst().MitPdf("a.pdf", 10), einstellungen);
        return (vm, sammlung, einstellungen);
    }

    private static Blatt Neu(int seite) => new("a.pdf", seite);

    [Fact]
    public void Kacheln_folgen_der_Ladereihenfolge_mit_Dateiname_und_Seite()
    {
        var (vm, sammlung, _) = Erstellen();
        sammlung.Hinzufuegen(new Blatt(Path.Combine("ordner", "x.pdf"), 3));
        sammlung.Hinzufuegen(Neu(1));
        vm.Aktualisieren();

        Assert.Equal(["x.pdf", "a.pdf"], vm.Kacheln.Select(k => k.Dateiname));
        Assert.Equal([3, 1], vm.Kacheln.Select(k => k.Seitennummer));
    }

    [Fact]
    public async Task Vorschau_wird_asynchron_geladen()
    {
        var (vm, sammlung, _) = Erstellen();
        sammlung.Hinzufuegen(Neu(1));
        vm.Aktualisieren();

        await vm.Kacheln[0].VorschauAufgabe;

        Assert.NotNull(vm.Kacheln[0].Vorschau);
        Assert.Equal(150, vm.Kacheln[0].Vorschau!.Breite);
    }

    [Fact]
    public async Task Fehlerhafte_Vorschau_wird_markiert_statt_zu_werfen()
    {
        var lese = new FakePdfLesedienst().MitFehler("a.pdf", PdfFehlerGrund.Defekt);
        var (vm, sammlung, _) = Erstellen(lese);
        sammlung.Hinzufuegen(Neu(1));
        vm.Aktualisieren();

        await vm.Kacheln[0].VorschauAufgabe;

        Assert.True(vm.Kacheln[0].VorschauFehlgeschlagen);
    }

    [Fact]
    public async Task Markierungsnummern_und_Drehung_werden_uebernommen()
    {
        var (vm, sammlung, _) = Erstellen();
        var a = Neu(1);
        var b = Neu(2);
        sammlung.Hinzufuegen(a);
        sammlung.Hinzufuegen(b);
        sammlung.Markieren(b.Id);
        sammlung.Markieren(a.Id);
        sammlung.Ersetzen(a.NachRechtsGedreht());
        vm.Aktualisieren();
        await Task.WhenAll(vm.Kacheln.Select(k => k.VorschauAufgabe));

        Assert.Equal(sammlung.MarkierungsNummer(a.Id), vm.Kacheln[0].MarkierungsNummer);
        Assert.Equal(sammlung.MarkierungsNummer(b.Id), vm.Kacheln[1].MarkierungsNummer);
        Assert.True(vm.Kacheln[0].IstMarkiert);
        Assert.Equal(90, vm.Kacheln[0].DrehungGrad);
        Assert.Equal(0, vm.Kacheln[1].DrehungGrad);
    }

    [Fact]
    public void Entmarkieren_entfernt_Nummer_und_Nachruecken_wird_abgebildet()
    {
        var (vm, sammlung, _) = Erstellen();
        var a = Neu(1);
        var b = Neu(2);
        sammlung.Hinzufuegen(a);
        sammlung.Hinzufuegen(b);
        sammlung.Markieren(a.Id);
        sammlung.Markieren(b.Id);
        vm.Aktualisieren();
        sammlung.MarkierungAufheben(a.Id);
        vm.Aktualisieren();

        Assert.Null(vm.Kacheln[0].MarkierungsNummer);
        Assert.Equal(1, vm.Kacheln[1].MarkierungsNummer);
    }

    [Fact]
    public void Entferntes_Blatt_verschwindet_und_behaelt_andere_Kacheln()
    {
        var (vm, sammlung, _) = Erstellen();
        var a = Neu(1);
        var b = Neu(2);
        sammlung.Hinzufuegen(a);
        sammlung.Hinzufuegen(b);
        vm.Aktualisieren();
        var kachelB = vm.Kacheln[1];

        sammlung.Entfernen(a.Id);
        vm.Aktualisieren();

        Assert.Single(vm.Kacheln);
        Assert.Same(kachelB, vm.Kacheln[0]);
    }

    [Fact]
    public async Task Ungeaenderte_Kacheln_werden_nicht_erneut_gerendert()
    {
        var lese = new ZaehlenderLesedienst();
        var (vm, sammlung, _) = Erstellen(lese);
        sammlung.Hinzufuegen(Neu(1));
        vm.Aktualisieren();
        await vm.Kacheln[0].VorschauAufgabe;
        vm.Aktualisieren();
        await vm.Kacheln[0].VorschauAufgabe;

        Assert.Equal(1, lese.Aufrufe);
    }

    [Theory]
    [InlineData(0, 25)]
    [InlineData(10, 25)]
    [InlineData(100, 100)]
    [InlineData(112, 100)]
    [InlineData(113, 125)]
    [InlineData(500, 300)]
    public void Zoom_wird_begrenzt_und_auf_25er_Schritte_gerastet(int eingabe, int erwartet)
    {
        var (vm, _, _) = Erstellen();
        vm.ZoomSetzen(eingabe);
        Assert.Equal(erwartet, vm.ZoomProzent);
    }

    [Fact]
    public void Zoom_Standard_ist_100_und_Schritte_per_Command()
    {
        var (vm, _, _) = Erstellen();
        Assert.Equal(100, vm.ZoomProzent);
        vm.ZoomVergroessernCommand.Execute(null);
        Assert.Equal(125, vm.ZoomProzent);
        vm.ZoomVerkleinernCommand.Execute(null);
        vm.ZoomVerkleinernCommand.Execute(null);
        Assert.Equal(75, vm.ZoomProzent);
    }

    [Fact]
    public async Task Zoom_aendert_Kachelgroesse_und_rendert_in_neuer_Breite()
    {
        var (vm, sammlung, _) = Erstellen();
        sammlung.Hinzufuegen(Neu(1));
        vm.Aktualisieren();
        await vm.Kacheln[0].VorschauAufgabe;

        vm.ZoomSetzen(200);
        await vm.Kacheln[0].VorschauAufgabe;

        Assert.Equal(300, vm.Kacheln[0].Breite);
        Assert.Equal(300, vm.Kacheln[0].Vorschau!.Breite);
    }

    [Fact]
    public async Task Zoom_wird_gemerkt_und_beim_Start_geladen()
    {
        var (vm, sammlung, einstellungen) = Erstellen();
        vm.ZoomSetzen(175);
        await Task.Delay(100);
        Assert.Equal(175, (await einstellungen.LadenAsync()).ZoomProzent);

        var neu = new HauptansichtViewModel(sammlung, new FakePdfLesedienst(), einstellungen);
        await neu.InitialisierenAsync();
        Assert.Equal(175, neu.ZoomProzent);
    }

    [Fact]
    public void Klick_loest_Hook_mit_Blatt_Id_aus()
    {
        var (vm, sammlung, _) = Erstellen();
        var a = Neu(1);
        sammlung.Hinzufuegen(a);
        vm.Aktualisieren();
        BlattId? erhalten = null;
        vm.KachelGeklickt += (_, e) => erhalten = e.Id;

        vm.KachelKlickenCommand.Execute(vm.Kacheln[0]);

        Assert.Equal(a.Id, erhalten);
    }
}
