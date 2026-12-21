namespace PdfArranger.App.Dienste;

/// <summary>Reine Auswertung der Kommandozeilenargumente zu vollständigen Dateipfaden.</summary>
public static class StartArgumente
{
    /// <summary>
    /// Wandelt rohe Argumente in vollständige Pfade (relativ zu <paramref name="arbeitsverzeichnis"/>).
    /// Optionen mit führendem „-“ und leere Einträge werden ignoriert, file://-URIs aufgelöst;
    /// Reihenfolge und Mehrfachnennungen bleiben erhalten. Nicht-PDF prüft später der Ladedienst.
    /// </summary>
    public static IReadOnlyList<string> Pfade(IEnumerable<string?> argumente, string arbeitsverzeichnis)
    {
        ArgumentNullException.ThrowIfNull(argumente);
        ArgumentException.ThrowIfNullOrWhiteSpace(arbeitsverzeichnis);
        var ohneOptionen = argumente.Where(a => !string.IsNullOrWhiteSpace(a) && !a.TrimStart().StartsWith('-'));
        var ergebnis = new List<string>();
        foreach (var pfad in DropPfade.Lokale(ohneOptionen))
            ergebnis.Add(Path.GetFullPath(pfad.Trim(), arbeitsverzeichnis));
        return ergebnis;
    }
}
