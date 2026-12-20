namespace PdfArranger.App.Logik;

/// <summary>Lage einer Zeile (inklusive Abschnittskopf) in der Spalte: Oberkante und Höhe in dp.</summary>
public readonly record struct ZeilenLage(double Oben, double Hoehe)
{
    public double Unten => Oben + Hoehe;

    public double Mitte => Oben + Hoehe / 2;
}

/// <summary>
/// Reine Berechnung der Zielposition beim Umsortieren der Sammelspalte: Mausposition -> Einfügeindex
/// (Lücke vor Zeile i, 0..Anzahl) -> Zielindex für <c>Sammlung.Verschieben</c>.
/// </summary>
public static class EinfuegePosition
{
    /// <summary>Lücke (0..Anzahl), in die an Höhe <paramref name="y"/> eingefügt würde: vor der ersten Zeile, deren Mitte unterhalb liegt.</summary>
    public static int Einfuegeindex(IReadOnlyList<ZeilenLage> zeilen, double y)
    {
        ArgumentNullException.ThrowIfNull(zeilen);
        for (var i = 0; i < zeilen.Count; i++)
            if (y < zeilen[i].Mitte)
                return i;
        return zeilen.Count;
    }

    /// <summary>Höhe der Einfügemarke für die Lücke <paramref name="einfuegeindex"/> (Oberkante der Zeile bzw. Unterkante der letzten).</summary>
    public static double MarkeY(IReadOnlyList<ZeilenLage> zeilen, int einfuegeindex)
    {
        ArgumentNullException.ThrowIfNull(zeilen);
        ArgumentOutOfRangeException.ThrowIfNegative(einfuegeindex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(einfuegeindex, zeilen.Count);
        if (zeilen.Count == 0)
            return 0;
        return einfuegeindex == zeilen.Count ? zeilen[^1].Unten : zeilen[einfuegeindex].Oben;
    }

    /// <summary>
    /// Index, an dem das Blatt nach dem Verschieben steht. Wird es nach unten gezogen, rückt die Lücke
    /// durch das Herausnehmen um eins nach vorn. Ergebnis = <paramref name="quellIndex"/> bedeutet: keine Änderung.
    /// </summary>
    public static int Zielindex(int quellIndex, int einfuegeindex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quellIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(einfuegeindex);
        return einfuegeindex > quellIndex ? einfuegeindex - 1 : einfuegeindex;
    }
}
