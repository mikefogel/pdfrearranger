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
    private int? _markierungsNummer;

    public bool IstMarkiert => MarkierungsNummer is not null;

    [ObservableProperty]
    private double _breite;

    [ObservableProperty]
    private double _hoehe;

    /// <summary>Gerenderte Vorschau; null, solange sie noch lädt.</summary>
    [ObservableProperty]
    private Bilddaten? _vorschau;

    [ObservableProperty]
    private bool _vorschauFehlgeschlagen;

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
