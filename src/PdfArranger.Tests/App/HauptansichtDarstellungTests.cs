using PdfArranger.App.ViewModels;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class HauptansichtDarstellungTests
{
    private static (HauptansichtViewModel Vm, Sammlung Sammlung) Erstellen()
    {
        var sammlung = new Sammlung();
        var vm = new HauptansichtViewModel(sammlung, new FakePdfLesedienst().MitPdf("a.pdf", 10), new FakeEinstellungenDienst());
        return (vm, sammlung);
    }

    [Fact]
    public void Leerzustand_gilt_nur_ohne_Kacheln()
    {
        var (vm, sammlung) = Erstellen();
        Assert.True(vm.IstLeer);
        sammlung.Hinzufuegen(new Blatt("a.pdf", 1));
        vm.Aktualisieren();
        Assert.False(vm.IstLeer);
    }

    [Fact]
    public void Beschriftung_ist_unter_50_Prozent_ausgeblendet()
    {
        var (vm, sammlung) = Erstellen();
        sammlung.Hinzufuegen(new Blatt("a.pdf", 1));
        vm.Aktualisieren();
        Assert.True(vm.Kacheln[0].BeschriftungSichtbar);
        vm.ZoomSetzen(25);
        Assert.False(vm.Kacheln[0].BeschriftungSichtbar);
        vm.ZoomSetzen(50);
        Assert.True(vm.Kacheln[0].BeschriftungSichtbar);
    }

    [Fact]
    public void Automationname_nennt_Position_Quelle_und_Markierung()
    {
        var (vm, sammlung) = Erstellen();
        sammlung.Hinzufuegen(new Blatt("a.pdf", 1));
        sammlung.Hinzufuegen(new Blatt("ordner/b.pdf", 2));
        vm.Aktualisieren();
        Assert.Equal("Blatt 2, b.pdf Seite 2, nicht markiert", vm.Kacheln[1].AutomationName);
    }
}
