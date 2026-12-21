namespace PdfArranger.App.Logik;

/// <summary>Reine Regel für die Abschnittsköpfe der Sammelspalte („Zum Speichern“ / „Weitere Blätter“).</summary>
public static class SammelspalteAbschnitte
{
    public const string ZumSpeichern = "Zum Speichern";

    public const string WeitereBlaetter = "Weitere Blätter";

    /// <summary>
    /// Liefert je Zeile den Abschnittskopf, der über ihr steht (sonst null). Köpfe gibt es nur, wenn die markierten
    /// Blätter einen zusammenhängenden Block am Anfang bilden und unmarkierte Blätter folgen.
    /// </summary>
    public static IReadOnlyList<string?> Koepfe(IReadOnlyList<bool> markiert)
    {
        ArgumentNullException.ThrowIfNull(markiert);
        var koepfe = new string?[markiert.Count];
        if (markiert.Count == 0)
            return koepfe;

        var blockLaenge = 0;
        while (blockLaenge < markiert.Count && markiert[blockLaenge])
            blockLaenge++;
        for (var i = blockLaenge; i < markiert.Count; i++)
            if (markiert[i])
                return koepfe; // verstreut: keine Köpfe

        if (blockLaenge == 0 || blockLaenge == markiert.Count)
            return koepfe; // nur ein Abschnitt: keine Köpfe

        koepfe[0] = ZumSpeichern;
        koepfe[blockLaenge] = WeitereBlaetter;
        return koepfe;
    }
}
