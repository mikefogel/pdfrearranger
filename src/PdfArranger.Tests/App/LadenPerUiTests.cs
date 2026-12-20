using PdfArranger.App.Dienste;
using PdfArranger.App.ViewModels;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class LadenPerUiTests
{
    private sealed class MerkLadedienst : ILadedienst
    {
        public List<IReadOnlyList<string>> Aufrufe { get; } = [];

        public Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default)
        {
            Aufrufe.Add(pfade);
            foreach (var pfad in pfade)
                sammlung.Hinzufuegen(new Blatt(pfad, 1));
            return Task.FromResult(new LadeErgebnis(pfade.Count, 0, [], []));
        }
    }

    [Fact]
    public async Task Dateidialog_laedt_gewaehlte_Dateien_und_aktualisiert_Zaehler()
    {
        var dialog = new FakeDateiDialogDienst { GewaehlteDateien = ["a.pdf", "b.pdf"] };
        var lade = new MerkLadedienst();
        var vm = new MainWindowViewModel(lade, new UiMeldungsDienst(), dialog, new Fakes.FakeSpeicherDienst());
        var geaendert = 0;
        vm.ZustandGeaendert += (_, _) => geaendert++;

        await vm.PdfLadenCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.AnzahlBlaetter);
        Assert.Equal(1, geaendert);
        Assert.True(vm.AlleMarkierenCommand.CanExecute(null));
    }

    [Fact]
    public async Task Abbruch_im_Dialog_laedt_nichts()
    {
        var lade = new MerkLadedienst();
        var vm = new MainWindowViewModel(lade, new UiMeldungsDienst(), new FakeDateiDialogDienst(), new Fakes.FakeSpeicherDienst());

        await vm.PdfLadenCommand.ExecuteAsync(null);

        Assert.Empty(lade.Aufrufe);
        Assert.Equal(0, vm.AnzahlBlaetter);
    }

    [Fact]
    public async Task Nachladen_haengt_hinten_an_und_behaelt_Bestand()
    {
        var dialog = new FakeDateiDialogDienst { GewaehlteDateien = ["a.pdf"] };
        var vm = new MainWindowViewModel(new MerkLadedienst(), new UiMeldungsDienst(), dialog, new Fakes.FakeSpeicherDienst());
        await vm.PdfLadenCommand.ExecuteAsync(null);
        dialog.GewaehlteDateien = ["b.pdf"];

        await vm.PdfLadenCommand.ExecuteAsync(null);

        Assert.Equal(["a.pdf", "b.pdf"], vm.Sammlung.Blaetter.Select(b => b.Quelldatei));
    }

    [Fact]
    public async Task Meldungen_des_Ladedienstes_erscheinen_in_der_Statuszeile()
    {
        var status = new UiMeldungsDienst();
        var lesen = new FakePdfLesedienst().MitPdf("a.pdf", 1);
        var lade = new Ladedienst(lesen, new FakeBlattPruefer(), status);
        var vm = new MainWindowViewModel(lade, status, new FakeDateiDialogDienst(), new Fakes.FakeSpeicherDienst());

        await vm.LadePfadeAsync(["notiz.txt"]);

        Assert.Contains("notiz.txt", vm.StatusText);
        Assert.Equal(0, vm.AnzahlBlaetter);
    }

    [Fact]
    public void Drop_verwirft_Elemente_ohne_lokalen_Pfad_und_behaelt_Reihenfolge()
    {
        var pfade = DropPfade.Lokale(["a.pdf", null, "", "a.pdf", "x.txt"]);

        Assert.Equal(["a.pdf", "a.pdf", "x.txt"], pfade);
    }
}
