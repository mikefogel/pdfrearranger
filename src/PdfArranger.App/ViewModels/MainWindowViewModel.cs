using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PdfArranger.App.Dienste;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>
/// Hält Sammlung, Markierung und Bearbeitung und spiegelt deren Zustand in den Menü-Commands.
/// Wer die Sammlung außerhalb der Commands verändert (z. B. Kachel-Klick, Drag &amp; Drop),
/// ruft danach <see cref="SammlungGeaendert"/> auf; das löst <see cref="ZustandGeaendert"/> aus.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly ILadedienst _ladedienst;
    private readonly IStatuszeile _statuszeile;

    public MainWindowViewModel(ILadedienst ladedienst, IStatuszeile statuszeile)
    {
        _ladedienst = ladedienst ?? throw new ArgumentNullException(nameof(ladedienst));
        _statuszeile = statuszeile ?? throw new ArgumentNullException(nameof(statuszeile));
        Sammlung = new Sammlung();
        Markierung = new Markierung(Sammlung);
        Bearbeitung = new Bearbeitung(Sammlung);
        _statuszeile.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusIstFehler));
        };
    }

    public string Titel => "PDF-Arranger";

    public Sammlung Sammlung { get; }

    public Markierung Markierung { get; }

    public Bearbeitung Bearbeitung { get; }

    public string StatusText => _statuszeile.Text;

    public bool StatusIstFehler => _statuszeile.IstFehler;

    public int AnzahlBlaetter => Sammlung.Anzahl;

    public int AnzahlMarkiert => Sammlung.AnzahlMarkiert;

    public bool HatMarkierung => Sammlung.AnzahlMarkiert > 0;

    /// <summary>Wird nach jeder Änderung der Sammlung ausgelöst (Beobachtungs-Ereignis für Views).</summary>
    public event EventHandler? ZustandGeaendert;

    /// <summary>Meldet eine Änderung an Sammlung/Markierung und aktualisiert Zähler und Menüzustände.</summary>
    public void SammlungGeaendert()
    {
        OnPropertyChanged(nameof(AnzahlBlaetter));
        OnPropertyChanged(nameof(AnzahlMarkiert));
        OnPropertyChanged(nameof(HatMarkierung));
        AlleMarkierenCommand.NotifyCanExecuteChanged();
        MarkierungAufhebenCommand.NotifyCanExecuteChanged();
        MarkierteNachLinksDrehenCommand.NotifyCanExecuteChanged();
        MarkierteNachRechtsDrehenCommand.NotifyCanExecuteChanged();
        MarkierteLoeschenCommand.NotifyCanExecuteChanged();
        MarkierteBlaetterSpeichernCommand.NotifyCanExecuteChanged();
        ZustandGeaendert?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lädt die Dateien über den Ladedienst und hängt sie hinten an (Dateidialog/Drop folgen in AP19).</summary>
    public async Task LadePfadeAsync(IReadOnlyList<string> pfade, CancellationToken ct = default)
    {
        try
        {
            await _ladedienst.LadeAsync(Sammlung, pfade, ct);
        }
        finally
        {
            SammlungGeaendert();
        }
    }

    // Platzhalter: Dateidialog und Ablauf folgen in AP19 (Laden) und AP20 (Speichern).
    [RelayCommand]
    private void PdfLaden()
    {
    }

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private void MarkierteBlaetterSpeichern()
    {
    }

    [RelayCommand(CanExecute = nameof(HatBlaetter))]
    private void AlleMarkieren() => Aendern(Markierung.AlleMarkieren);

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private void MarkierungAufheben() => Aendern(Markierung.MarkierungAufheben);

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private void MarkierteNachLinksDrehen() => Aendern(Bearbeitung.MarkierteNachLinksDrehen);

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private void MarkierteNachRechtsDrehen() => Aendern(Bearbeitung.MarkierteNachRechtsDrehen);

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private void MarkierteLoeschen() => Aendern(() => Bearbeitung.MarkierteLoeschen());

    private bool HatBlaetter() => Sammlung.Anzahl > 0;

    private void Aendern(Action aktion)
    {
        aktion();
        SammlungGeaendert();
    }
}
