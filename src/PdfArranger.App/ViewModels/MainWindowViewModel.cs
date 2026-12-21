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
    private readonly IDateiDialogDienst _dateiDialog;
    private readonly ISpeicherDienst _speicherdienst;
    private readonly IMeldungsDienst _meldungen;
    private HauptansichtViewModel? _hauptansicht;

    /// <summary>Ab dieser Anzahl markierter Blätter fragt Entf vor dem Löschen nach.</summary>
    public const int LoeschRueckfrageAb = 5;

    public MainWindowViewModel(ILadedienst ladedienst, IStatuszeile statuszeile, IDateiDialogDienst dateiDialog,
        ISpeicherDienst speicherdienst, IMeldungsDienst meldungen)
    {
        _meldungen = meldungen ?? throw new ArgumentNullException(nameof(meldungen));
        _speicherdienst = speicherdienst ?? throw new ArgumentNullException(nameof(speicherdienst));
        _dateiDialog = dateiDialog ?? throw new ArgumentNullException(nameof(dateiDialog));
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

    public string Titel => "PDF ReArranger";

    public Sammlung Sammlung { get; }

    /// <summary>Kachelraster der Hauptansicht; wird vom CompositionRoot gesetzt (null, solange nicht zusammengesetzt).</summary>
    public HauptansichtViewModel? Hauptansicht
    {
        get => _hauptansicht;
        set
        {
            if (_hauptansicht is { } alt)
            {
                alt.KachelGeklickt -= OnKachelGeklickt;
                alt.KachelEntfernenAngefordert -= OnKachelEntfernen;
                alt.KachelDrehenAngefordert -= OnKachelDrehen;
            }
            _hauptansicht = value;
            if (value is null) return;
            value.KachelGeklickt += OnKachelGeklickt;
            value.KachelEntfernenAngefordert += OnKachelEntfernen;
            value.KachelDrehenAngefordert += OnKachelDrehen;
        }
    }

    /// <summary>Sammelspalte; wird vom CompositionRoot gesetzt (null, solange nicht zusammengesetzt).</summary>
    public SammelspalteViewModel? Sammelspalte { get; set; }

    public Markierung Markierung { get; }

    public Bearbeitung Bearbeitung { get; }

    public string StatusText => _statuszeile.Text;

    public bool StatusIstFehler => _statuszeile.IstFehler;

    public int AnzahlBlaetter => Sammlung.Anzahl;

    public int AnzahlMarkiert => Sammlung.AnzahlMarkiert;

    /// <summary>Zähler der Statuszeile, z. B. „12 Blätter · 3 markiert“.</summary>
    public string ZaehlerText =>
        $"{AnzahlBlaetter} {(AnzahlBlaetter == 1 ? "Blatt" : "Blätter")} · {AnzahlMarkiert} markiert";

    public bool HatMarkierung => Sammlung.AnzahlMarkiert > 0;

    /// <summary>Wird nach jeder Änderung der Sammlung ausgelöst (Beobachtungs-Ereignis für Views).</summary>
    public event EventHandler? ZustandGeaendert;

    /// <summary>Meldet eine Änderung an Sammlung/Markierung und aktualisiert Zähler und Menüzustände.</summary>
    public void SammlungGeaendert()
    {
        OnPropertyChanged(nameof(AnzahlBlaetter));
        OnPropertyChanged(nameof(AnzahlMarkiert));
        OnPropertyChanged(nameof(ZaehlerText));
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

    [RelayCommand]
    private async Task PdfLadenAsync()
    {
        var pfade = await _dateiDialog.PdfDateienWaehlenAsync();
        if (pfade.Count > 0)
            await LadePfadeAsync(pfade);
    }

    [RelayCommand(CanExecute = nameof(HatMarkierung))]
    private async Task MarkierteBlaetterSpeichernAsync()
    {
        try
        {
            await _speicherdienst.SpeichernAsync(Sammlung);
        }
        finally
        {
            SammlungGeaendert();
        }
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
    private async Task MarkierteLoeschenAsync()
    {
        var anzahl = Sammlung.AnzahlMarkiert;
        if (anzahl >= LoeschRueckfrageAb && !await _meldungen.LoeschenBestaetigenAsync(anzahl))
            return;

        Aendern(() => Bearbeitung.MarkierteLoeschen());
    }

    /// <summary>Klick, Strg+Klick oder Shift+Klick auf ein Blatt; Shift ohne Anker zeigt nur einen Hinweis.</summary>
    public void KachelKlick(BlattId id, KlickModus modus)
    {
        if (!Sammlung.Enthaelt(id))
            return;

        switch (modus)
        {
            case KlickModus.Shift:
                if (!Markierung.ShiftKlick(id))
                {
                    _meldungen.Informieren("Zuerst ein Blatt markieren");
                    return;
                }
                break;
            case KlickModus.Strg:
                Markierung.StrgKlick(id);
                break;
            default:
                Markierung.Klick(id);
                break;
        }
        SammlungGeaendert();
    }

    /// <summary>Kontextmenü „Entfernen“: löscht nur dieses Blatt, ohne Rückfrage.</summary>
    public void BlattEntfernen(BlattId id)
    {
        if (!Bearbeitung.Entfernen(id))
            return;
        SammlungGeaendert();
        _meldungen.Informieren("Blatt entfernt");
    }

    public void BlattDrehen(BlattId id, bool nachLinks)
    {
        if (!Sammlung.Enthaelt(id))
            return;
        if (nachLinks) Bearbeitung.NachLinksDrehen(id);
        else Bearbeitung.NachRechtsDrehen(id);
        SammlungGeaendert();
    }

    private void OnKachelGeklickt(object? sender, KachelKlickEventArgs e) => KachelKlick(e.Id, e.Modus);

    private void OnKachelEntfernen(object? sender, KachelEntfernenEventArgs e) => BlattEntfernen(e.Id);

    private void OnKachelDrehen(object? sender, KachelDrehenEventArgs e) => BlattDrehen(e.Id, e.NachLinks);

    private bool HatBlaetter() => Sammlung.Anzahl > 0;

    private void Aendern(Action aktion)
    {
        aktion();
        SammlungGeaendert();
    }
}
