using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>
/// Zeile der Sammelspalte. Zustand (Vorschau, Drehung, Markierung) kommt aus der gemeinsamen
/// <see cref="KachelViewModel"/> der Hauptansicht, damit Vorschauen nicht doppelt gerendert werden.
/// </summary>
public sealed partial class SammelspaltenEintrag : ObservableObject
{
    public SammelspaltenEintrag(KachelViewModel kachel, Action<BlattId, bool> drehen, Action<BlattId> entfernen)
    {
        Kachel = kachel ?? throw new ArgumentNullException(nameof(kachel));
        ArgumentNullException.ThrowIfNull(drehen);
        ArgumentNullException.ThrowIfNull(entfernen);
        NachLinksDrehenCommand = new RelayCommand(() => drehen(Id, true));
        NachRechtsDrehenCommand = new RelayCommand(() => drehen(Id, false));
        EntfernenCommand = new RelayCommand(() => entfernen(Id));
    }

    public KachelViewModel Kachel { get; }

    public BlattId Id => Kachel.Id;

    public string Dateiname => Kachel.Dateiname;

    public string SeitenText => $"S. {Kachel.Seitennummer}";

    public IRelayCommand NachLinksDrehenCommand { get; }

    public IRelayCommand NachRechtsDrehenCommand { get; }

    public IRelayCommand EntfernenCommand { get; }

    /// <summary>Position in der Spalte (1-basiert), für den Screenreader-Namen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutomationName))]
    private int _position;

    /// <summary>Abschnittskopf über dieser Zeile; null, wenn keiner angezeigt wird.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HatAbschnittKopf))]
    private string? _abschnittKopf;

    public bool HatAbschnittKopf => AbschnittKopf is not null;

    public string AutomationName =>
        $"Spalte Position {Position}, {Dateiname} Seite {Kachel.Seitennummer}, "
        + (Kachel.MarkierungsNummer is { } n ? $"markiert als Nummer {n}" : "nicht markiert");

    internal void MarkierungGeaendert() => OnPropertyChanged(nameof(AutomationName));
}
