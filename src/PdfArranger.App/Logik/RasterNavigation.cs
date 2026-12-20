namespace PdfArranger.App.Logik;

/// <summary>Richtung einer Tastaturnavigation im Kachelraster.</summary>
public enum RasterRichtung
{
    Links,
    Rechts,
    Hoch,
    Runter,
    Anfang,
    Ende
}

/// <summary>Reine Fokus-Navigation in einem zeilenweise gefüllten Raster mit fester Spaltenzahl.</summary>
public static class RasterNavigation
{
    /// <summary>
    /// Liefert den Index der Kachel, auf die der Fokus wandert. Am Rand bleibt der Fokus stehen; Hoch/Runter
    /// springen eine Zeile, wobei die letzte (kürzere) Zeile bei Runter auf die letzte Kachel begrenzt wird.
    /// Ohne bisherigen Fokus (aktuell &lt; 0) landet der Fokus auf der ersten Kachel. Leeres Raster: null.
    /// </summary>
    public static int? Ziel(int aktuell, int anzahl, int spalten, RasterRichtung richtung)
    {
        if (anzahl <= 0)
            return null;
        if (aktuell < 0 || aktuell >= anzahl)
            return 0;

        var s = Math.Max(1, spalten);
        return richtung switch
        {
            RasterRichtung.Links => Math.Max(0, aktuell - 1),
            RasterRichtung.Rechts => Math.Min(anzahl - 1, aktuell + 1),
            RasterRichtung.Hoch => aktuell - s >= 0 ? aktuell - s : aktuell,
            RasterRichtung.Runter => aktuell + s < anzahl ? aktuell + s : LetzteZeileBegrenzen(aktuell, anzahl, s),
            RasterRichtung.Anfang => 0,
            RasterRichtung.Ende => anzahl - 1,
            _ => aktuell
        };
    }

    // In der letzten Zeile gibt es kein Weiter; steht man in der vorletzten Zeile, geht es auf die letzte Kachel.
    private static int LetzteZeileBegrenzen(int aktuell, int anzahl, int spalten) =>
        aktuell / spalten < (anzahl - 1) / spalten ? anzahl - 1 : aktuell;
}
