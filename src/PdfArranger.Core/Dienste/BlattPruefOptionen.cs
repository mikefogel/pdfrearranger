namespace PdfArranger.Core.Dienste;

/// <summary>
/// Schwellen der Leer-Erkennung. Die Standardwerte sind bewusst vorsichtig: lieber ein leeres Blatt übersehen
/// als echten Inhalt entfernen.
/// <para>
/// Kalibrierung (AP9a) an 271 künstlich erzeugten Scans bei Renderbreite 800 (96 leere Seiten mit Rauschen,
/// Grauschleier, Randschatten, Staub, Schräglage, JPEG, Durchscheinen; 175 Seiten mit schwachem Inhalt: einzelne
/// Zeile, heller Stempel, kleines Logo, dünne Linie, blasse Handschrift/Bleistift, Seitenzahl in Kopf-/Fußzeile,
/// normale Textseiten). Alle Kombinationen aus Kontrast 12-100, Fleck 3-50 und Rand 0-10 % wurden gemessen.
/// Alter Standard (48/12/6 %): 58 von 175 Inhaltsseiten fälschlich als leer (u. a. jede Seitenzahl näher als
/// etwa 18 mm am Rand, Linien unter 0,15 mm, Hairline-Linien, blasse Stempel), nur 4 von 96 Leerseiten übersehen.
/// Neuer Standard (24/8/3 %): 0 von 175 Inhaltsseiten entfernt, 39 von 96 Leerseiten übersehen. Übersehen werden
/// vor allem Extremfälle (Randschatten ab etwa 8 mm, Schräglage ab 2° mit dunklem Scannerbett, Fasern, starkes
/// Durchscheinen, Rauschen ab Sigma 16, dicker Staub); übliches Rauschen, Grauschleier, Salz-und-Pfeffer, JPEG-
/// Artefakte und Papiertextur gelten weiterhin als leer. Höherer Kontrast, Fleck oder Rand entfernt jeweils
/// zuerst schwachen echten Inhalt; bei dem Zielkonflikt gewinnt „Inhalt behalten“. Die Gegenprobe mit echten
/// Scans steht noch aus.
/// </para>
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

    public BlattPruefOptionen(int kontrast = 24, int minFleckPixel = 8, double randanteil = 0.03, int renderBreite = 800)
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
