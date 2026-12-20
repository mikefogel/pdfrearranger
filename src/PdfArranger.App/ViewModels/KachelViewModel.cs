using CommunityToolkit.Mvvm.ComponentModel;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>Darstellung eines Blatts als Kachel der Hauptansicht (ohne Avalonia-Abhängigkeit).</summary>
public sealed partial class KachelViewModel : ObservableObject
{
    private CancellationTokenSource? _vorschauAbbruch;

    public KachelViewModel(Blatt blatt)
    {
        ArgumentNullException.ThrowIfNull(blatt);
        Blatt = blatt;
        Id = blatt.Id;
        Dateiname = Path.GetFileName(blatt.Quelldatei);
        Seitennummer = blatt.Seitennummer;
        DrehungGrad = blatt.Drehung.Grad;
    }

    public BlattId Id { get; }

    public Blatt Blatt { get; private set; }

    public string Dateiname { get; }

    public int Seitennummer { get; }

    public string Beschriftung => $"{Dateiname} · S. {Seitennummer}";

    [ObservableProperty]
    private int _drehungGrad;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IstMarkiert))]
    [NotifyPropertyChangedFor(nameof(AutomationName))]
    private int? _markierungsNummer;

    /// <summary>Position in der Hauptansicht (1-basiert), für den Screenreader-Namen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutomationName))]
    private int _position;

    /// <summary>Beschriftung unter der Kachel sichtbar (bei kleinem Zoom ausgeblendet).</summary>
    [ObservableProperty]
    private bool _beschriftungSichtbar = true;

    /// <summary>Screenreader-Name, z. B. „Blatt 3, Datei.pdf Seite 2, markiert als Nummer 1“.</summary>
    public string AutomationName =>
        $"Blatt {Position}, {Dateiname} Seite {Seitennummer}, "
        + (MarkierungsNummer is { } n ? $"markiert als Nummer {n}" : "nicht markiert");

    public bool IstMarkiert => MarkierungsNummer is not null;

    [ObservableProperty]
    private double _breite;

    [ObservableProperty]
    private double _hoehe;

    /// <summary>Gerenderte Vorschau; null, solange sie noch lädt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VorschauLaedt))]
    private Bilddaten? _vorschau;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VorschauLaedt))]
    private bool _vorschauFehlgeschlagen;

    /// <summary>Vorschau fehlt noch und ist nicht fehlgeschlagen: Platzhalter anzeigen.</summary>
    public bool VorschauLaedt => Vorschau is null && !VorschauFehlgeschlagen;

    /// <summary>Aufgabe des laufenden oder zuletzt beendeten Vorschau-Ladens (für Tests und Warten).</summary>
    public Task VorschauAufgabe { get; private set; } = Task.CompletedTask;

    internal int AngeforderteBreite { get; set; }

    internal void Aktualisieren(Blatt blatt, int? markierungsNummer)
    {
        Blatt = blatt;
        DrehungGrad = blatt.Drehung.Grad;
        MarkierungsNummer = markierungsNummer;
    }

    internal CancellationToken NeuenVorschauLaufStarten(Func<CancellationToken, Task> lauf)
    {
        VorschauLaufAbbrechen();
        var cts = new CancellationTokenSource();
        _vorschauAbbruch = cts;
        VorschauAufgabe = lauf(cts.Token);
        return cts.Token;
    }

    internal void VorschauLaufAbbrechen()
    {
        var cts = _vorschauAbbruch;
        _vorschauAbbruch = null;
        if (cts is null) return;
        cts.Cancel();
        cts.Dispose();
    }
}
