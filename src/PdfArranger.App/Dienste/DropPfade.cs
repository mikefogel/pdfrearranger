namespace PdfArranger.App.Dienste;

/// <summary>Reine Auswertung abgelegter Elemente; Nicht-PDF meldet anschließend der Ladedienst.</summary>
public static class DropPfade
{
    /// <summary>Verwirft Elemente ohne lokalen Pfad; Reihenfolge und Mehrfachnennungen bleiben erhalten.</summary>
    public static IReadOnlyList<string> Lokale(IEnumerable<string?> pfade)
    {
        ArgumentNullException.ThrowIfNull(pfade);
        return pfade.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!).ToList();
    }
}
