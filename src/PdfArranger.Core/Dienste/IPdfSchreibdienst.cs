using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Dienste;

public interface IPdfSchreibdienst
{
    /// <summary>
    /// Schreibt die Blätter in der gegebenen Reihenfolge in genau eine neue Datei. Die Drehung des Blatts
    /// wird zur Quell-Rotation addiert. Quelldateien bleiben unverändert. Wirft <see cref="PdfSchreibException"/>
    /// oder <see cref="PdfLeseException"/>; bei Fehler bleibt keine unvollständige Zieldatei zurück.
    /// </summary>
    Task SchreibeAsync(string zieldatei, IReadOnlyList<Blatt> blaetter, CancellationToken ct = default);
}
