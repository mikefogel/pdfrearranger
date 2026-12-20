namespace PdfArranger.Core.Dienste;

/// <summary>Persistierte Nutzereinstellungen. Unveränderlich und stets gültig.</summary>
public sealed record Einstellungen
{
    public const int ZoomMinimum = 25;
    public const int ZoomMaximum = 300;
    public const int ZoomSchritt = 25;
    public const int ZoomStandard = 100;

    public static Einstellungen Standard { get; } = new();

    public Einstellungen() { }

    /// <summary>Gespeicherte Blätter nach dem Speichern aus der Gesamtauswahl entfernen (Standard: an).</summary>
    public bool GespeicherteEntfernen { get; init; } = true;

    /// <summary>Vorschaugröße in Prozent (25 bis 300, Schritt 25, Standard 100).</summary>
    public int ZoomProzent
    {
        get => _zoomProzent;
        init => _zoomProzent = IstGueltigerZoom(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), value, "Zoom muss 25 bis 300 in 25er-Schritten sein.");
    }

    private readonly int _zoomProzent = ZoomStandard;

    public static bool IstGueltigerZoom(int prozent) =>
        prozent is >= ZoomMinimum and <= ZoomMaximum && prozent % ZoomSchritt == 0;
}
