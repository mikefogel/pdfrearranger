namespace PdfArranger.App.Dienste;

/// <summary>Reine Auswertung abgelegter Elemente; Nicht-PDF meldet anschließend der Ladedienst.</summary>
public static class DropPfade
{
    /// <summary>
    /// Wandelt Einträge in lokale Pfade. Einträge dürfen Pfade oder file://-URIs (Prozent-kodiert,
    /// z. B. Linux/Wayland) sein. Leere Einträge und Nicht-file-URIs werden verworfen;
    /// Reihenfolge und Mehrfachnennungen bleiben erhalten.
    /// </summary>
    public static IReadOnlyList<string> Lokale(IEnumerable<string?> pfade)
    {
        ArgumentNullException.ThrowIfNull(pfade);
        var ergebnis = new List<string>();
        foreach (var eintrag in pfade)
            if (Lokal(eintrag) is { } pfad)
                ergebnis.Add(pfad);
        return ergebnis;
    }

    private static string? Lokal(string? eintrag)
    {
        if (string.IsNullOrWhiteSpace(eintrag))
            return null;
        var text = eintrag.Trim();
        if (!text.Contains("://", StringComparison.Ordinal) &&
            !text.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            return eintrag; // gewöhnlicher Pfad
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || !uri.IsFile)
            return null;
        var lokal = uri.LocalPath;
        return string.IsNullOrWhiteSpace(lokal) ? null : lokal;
    }
}
