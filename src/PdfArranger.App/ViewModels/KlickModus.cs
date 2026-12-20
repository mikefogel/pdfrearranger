namespace PdfArranger.App.ViewModels;

/// <summary>Art des Klicks auf eine Kachel (Modifier-Tasten).</summary>
public enum KlickModus
{
    /// <summary>Einfacher Klick bzw. Leertaste/Enter: Markierung umschalten.</summary>
    Normal,

    /// <summary>Strg+Klick: einzeln umschalten.</summary>
    Strg,

    /// <summary>Shift+Klick: Bereich vom Anker bis zur Kachel markieren.</summary>
    Shift
}
