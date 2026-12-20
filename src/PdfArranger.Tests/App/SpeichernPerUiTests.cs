using PdfArranger.App.Dienste;
using PdfArranger.App.ViewModels;
using PdfArranger.App.Views;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;
using PdfArranger.Tests.Fakes;

namespace PdfArranger.Tests.App;

public class SpeichernPerUiTests
{
    private sealed class KeinLadedienst : ILadedienst
    {
        public Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default) =>
            Task.FromResult(new LadeErgebnis(0, 0, [], []));
    }

    private static MainWindowViewModel Erstellen(FakeSpeicherDienst speicher, int blaetter, bool allesMarkieren)
    {
        var vm = new MainWindowViewModel(new KeinLadedienst(), new UiMeldungsDienst(), new FakeDateiDialogDienst(), speicher, new Fakes.FakeMeldungsDienst());
        for (var i = 1; i <= blaetter; i++)
            vm.Sammlung.Hinzufuegen(new Blatt("a.pdf", i));
        if (allesMarkieren)
            vm.Markierung.AlleMarkieren();
        vm.SammlungGeaendert();
        return vm;
    }

    [Fact]
    public async Task Speichern_ruft_den_Speicherdienst_auf()
    {
        var speicher = new FakeSpeicherDienst();
        var vm = Erstellen(speicher, 2, true);

        await vm.MarkierteBlaetterSpeichernCommand.ExecuteAsync(null);

        Assert.Equal(1, speicher.Aufrufe);
    }

    [Fact]
    public async Task Nach_Speichern_mit_Entfernen_werden_Zaehler_und_Menues_aktualisiert()
    {
        var speicher = new FakeSpeicherDienst
        {
            Aktion = s => new Bearbeitung(s).MarkierteLoeschen()
        };
        var vm = Erstellen(speicher, 2, true);
        var geaendert = 0;
        vm.ZustandGeaendert += (_, _) => geaendert++;

        await vm.MarkierteBlaetterSpeichernCommand.ExecuteAsync(null);

        Assert.Equal(0, vm.AnzahlBlaetter);
        Assert.Equal(0, vm.AnzahlMarkiert);
        Assert.False(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.Equal(1, geaendert);
    }

    [Fact]
    public async Task Ohne_Entfernen_bleiben_Blaetter_und_Markierung_erhalten()
    {
        var speicher = new FakeSpeicherDienst();
        var vm = Erstellen(speicher, 2, true);

        await vm.MarkierteBlaetterSpeichernCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.AnzahlBlaetter);
        Assert.True(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
    }

    [Fact]
    public void Ohne_Markierung_ist_Speichern_deaktiviert()
    {
        var vm = Erstellen(new FakeSpeicherDienst(), 2, false);

        Assert.False(vm.MarkierteBlaetterSpeichernCommand.CanExecute(null));
    }

    [Fact]
    public async Task Unerwarteter_Fehler_aktualisiert_trotzdem_den_Zustand()
    {
        var speicher = new FakeSpeicherDienst { Fehler = new OperationCanceledException() };
        var vm = Erstellen(speicher, 1, true);
        var geaendert = 0;
        vm.ZustandGeaendert += (_, _) => geaendert++;

        await Assert.ThrowsAsync<OperationCanceledException>(() => vm.MarkierteBlaetterSpeichernCommand.ExecuteAsync(null));

        Assert.Equal(1, geaendert);
    }

    [Fact]
    public async Task Ueberschreib_Rueckfrage_ohne_Hauptfenster_lehnt_ab()
    {
        Assert.False(await new UiMeldungsDienst().UeberschreibenBestaetigenAsync("x.pdf"));
    }

    [Theory]
    [InlineData("a", "a.pdf")]
    [InlineData("a.PDF", "a.PDF")]
    [InlineData("  \"/tmp/b.pdf\" ", "/tmp/b.pdf")]
    [InlineData("c.txt", "c.txt.pdf")]
    public void SpeicherPfad_haengt_Endung_an_wenn_sie_fehlt(string eingabe, string erwartet) =>
        Assert.Equal(erwartet, SpeicherPfad.MitPdfEndung(eingabe));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SpeicherPfad_liefert_null_bei_leerer_Eingabe(string? eingabe) =>
        Assert.Null(SpeicherPfad.MitPdfEndung(eingabe));
}
