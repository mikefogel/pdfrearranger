using PdfArranger.App.Dienste;
using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.App;

public class MainWindowViewModelTests
{
    private sealed class FakeLadedienst : ILadedienst
    {
        public Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default)
        {
            foreach (var _ in pfade)
                sammlung.Hinzufuegen(NeuesBlatt());
            return Task.FromResult(new LadeErgebnis(pfade.Count, 0, [], []));
        }
    }

    private static int _zaehler;

    private static Blatt NeuesBlatt() => new Blatt("a.pdf", ++_zaehler);

    private static MainWindowViewModel Erstellen(out UiMeldungsDienst status)
    {
        status = new UiMeldungsDienst();
        return new MainWindowViewModel(new FakeLadedienst(), status, new Fakes.FakeDateiDialogDienst(), new Fakes.FakeSpeicherDienst(), status);
    }

    private static MainWindowViewModel MitBlaettern(int anzahl)
    {
        var vm = Erstellen(out _);
        for (var i = 0; i < anzahl; i++)
            vm.Sammlung.Hinzufuegen(NeuesBlatt());
        vm.SammlungGeaendert();
        return vm;
    }

    [Fact]
    public void Ohne_Blaetter_sind_nur_Laden_aktiv()
    {
        var vm = MitBlaettern(0);

        Assert.True(vm.PdfLadenCommand.CanExecute(null));
        Assert.False(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.False(vm.AlleMarkierenCommand.CanExecute(null));
        Assert.False(vm.MarkierungAufhebenCommand.CanExecute(null));
        Assert.False(vm.MarkierteLoeschenCommand.CanExecute(null));
    }

    [Fact]
    public void Ohne_Markierung_sind_Speichern_Drehen_Loeschen_deaktiviert_Alle_markieren_aktiv()
    {
        var vm = MitBlaettern(2);

        Assert.True(vm.AlleMarkierenCommand.CanExecute(null));
        Assert.False(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.False(vm.MarkierteNachLinksDrehenCommand.CanExecute(null));
        Assert.False(vm.MarkierteNachRechtsDrehenCommand.CanExecute(null));
        Assert.False(vm.MarkierteLoeschenCommand.CanExecute(null));
    }

    [Fact]
    public void Alle_markieren_aktiviert_Menueeintraege_und_Aufheben_deaktiviert_sie_wieder()
    {
        var vm = MitBlaettern(3);
        var aenderungen = 0;
        vm.ZustandGeaendert += (_, _) => aenderungen++;

        vm.AlleMarkierenCommand.Execute(null);

        Assert.Equal(3, vm.AnzahlMarkiert);
        Assert.True(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.True(vm.MarkierteLoeschenCommand.CanExecute(null));
        Assert.True(vm.MarkierungAufhebenCommand.CanExecute(null));
        Assert.Equal(1, aenderungen);

        vm.MarkierungAufhebenCommand.Execute(null);

        Assert.False(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.Equal(0, vm.AnzahlMarkiert);
    }

    [Fact]
    public void CanExecuteChanged_wird_bei_Markierungsaenderung_ausgeloest()
    {
        var vm = MitBlaettern(1);
        var ausgeloest = false;
        vm.MarkierteBlaetterSpeichernCommand.CanExecuteChanged += (_, _) => ausgeloest = true;

        vm.Markierung.Klick(vm.Sammlung.Blaetter[0].Id);
        vm.SammlungGeaendert();

        Assert.True(ausgeloest);
        Assert.True(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
    }

    [Fact]
    public void Markierte_loeschen_entfernt_Blaetter_und_deaktiviert_Eintraege()
    {
        var vm = MitBlaettern(3);
        vm.Markierung.Klick(vm.Sammlung.Blaetter[1].Id);
        vm.SammlungGeaendert();

        vm.MarkierteLoeschenCommand.Execute(null);

        Assert.Equal(2, vm.AnzahlBlaetter);
        Assert.False(vm.MarkierteLoeschenCommand.CanExecute(null));
    }

    [Fact]
    public void Markierte_drehen_dreht_nur_markierte()
    {
        var vm = MitBlaettern(2);
        var markiert = vm.Sammlung.Blaetter[0].Id;
        var anderes = vm.Sammlung.Blaetter[1].Id;
        vm.Markierung.Klick(markiert);
        vm.SammlungGeaendert();
        var vorher = vm.Sammlung.Blaetter[vm.Sammlung.IndexVon(anderes)];

        vm.MarkierteNachRechtsDrehenCommand.Execute(null);

        Assert.NotEqual(Drehung.Keine, vm.Sammlung.Blaetter[vm.Sammlung.IndexVon(markiert)].Drehung);
        Assert.Equal(vorher, vm.Sammlung.Blaetter[vm.Sammlung.IndexVon(anderes)]);
    }

    [Fact]
    public void Statuszeile_zeigt_Info_und_Fehler()
    {
        var vm = Erstellen(out var status);
        var geaendert = new List<string?>();
        vm.PropertyChanged += (_, e) => geaendert.Add(e.PropertyName);

        status.Informieren("3 leere Blätter übersprungen");
        Assert.Equal("3 leere Blätter übersprungen", vm.StatusText);
        Assert.False(vm.StatusIstFehler);

        status.FehlerMelden("x.pdf ist defekt");
        Assert.Equal("x.pdf ist defekt", vm.StatusText);
        Assert.True(vm.StatusIstFehler);
        Assert.Contains(nameof(MainWindowViewModel.StatusText), geaendert);
    }

    [Fact]
    public async Task Laden_haengt_Blaetter_an_und_aktualisiert_Zustand()
    {
        var vm = Erstellen(out _);

        await vm.LadePfadeAsync(["a.pdf", "b.pdf"]);

        Assert.Equal(2, vm.AnzahlBlaetter);
        Assert.True(vm.AlleMarkierenCommand.CanExecute(null));
    }

    [Fact]
    public async Task UiMeldungsdienst_ueberschreibt_standardmaessig_nicht()
    {
        Assert.False(await new UiMeldungsDienst().UeberschreibenBestaetigenAsync("x.pdf"));
    }
}
