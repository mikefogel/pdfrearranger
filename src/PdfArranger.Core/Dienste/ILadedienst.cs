using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Dienste;

/// <summary>Ergebnis eines Ladevorgangs.</summary>
/// <param name="HinzugefuegteBlaetter">Anzahl der neu angehängten Blätter.</param>
/// <param name="UebersprungeneLeerblaetter">Anzahl der als leer erkannten, nicht übernommenen Blätter.</param>
/// <param name="FehlerhafteDateien">Dateinamen defekter oder passwortgeschützter PDFs.</param>
/// <param name="IgnorierteDateien">Dateinamen von Nicht-PDF-Dateien.</param>
public sealed record LadeErgebnis(
    int HinzugefuegteBlaetter,
    int UebersprungeneLeerblaetter,
    IReadOnlyList<string> FehlerhafteDateien,
    IReadOnlyList<string> IgnorierteDateien);

public interface ILadedienst
{
    /// <summary>
    /// Lädt die Dateien und hängt ihre nicht leeren Blätter hinten an die Sammlung an.
    /// Bestehender Zustand bleibt unberührt. Meldungen gehen über <see cref="IMeldungsDienst"/>.
    /// Bei Abbruch wird <see cref="OperationCanceledException"/> geworfen; bereits vollständig geladene Dateien bleiben in der Sammlung.
    /// </summary>
    Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default);
}
