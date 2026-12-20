namespace PdfArranger.Core.Dienste;

/// <summary>
/// Schwellen der Leer-Erkennung. Die Standardwerte sind bewusst vorsichtig: lieber ein leeres Blatt übersehen
/// als echten Inhalt entfernen. Die endgültige Kalibrierung mit echten Scans folgt (AP9).
/// </summary>
public sealed record BlattPruefOptionen
{
    public static BlattPruefOptionen Standard { get; } = new();

    /// <summary>Mindestabweichung (0-255) der Helligkeit vom Hintergrund, ab der ein Pixel als Tinte zählt.</summary>
    public int Kontrast { get; }

    /// <summary>Mindestgröße (Pixel) eines zusammenhängenden Tintenbereichs, damit er als Inhalt zählt.</summary>
    public int MinFleckPixel { get; }

    /// <summary>Anteil (0 bis 0,5) der Breite/Höhe, der als Scanrand gilt; reine Randflecken zählen nicht.</summary>
    public double Randanteil { get; }

    /// <summary>Breite in Pixeln, auf der die Seite zur Bildprüfung gerendert wird.</summary>
    public int RenderBreite { get; }

    public BlattPruefOptionen(int kontrast = 48, int minFleckPixel = 12, double randanteil = 0.06, int renderBreite = 800)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(kontrast, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(kontrast, 255);
        ArgumentOutOfRangeException.ThrowIfLessThan(minFleckPixel, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(randanteil);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(randanteil, 0.5);
        ArgumentOutOfRangeException.ThrowIfLessThan(renderBreite, 1);
        Kontrast = kontrast;
        MinFleckPixel = minFleckPixel;
        Randanteil = randanteil;
        RenderBreite = renderBreite;
    }
}
