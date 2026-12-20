namespace PdfArranger.App.Views;

/// <summary>Normalisiert den im Speichern-Dialog eingegebenen Zielpfad.</summary>
public static class SpeicherPfad
{
    /// <summary>Entfernt Leerraum und hängt „.pdf“ an, falls es fehlt; <c>null</c> bei leerer Eingabe.</summary>
    public static string? MitPdfEndung(string? eingabe)
    {
        var pfad = eingabe?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(pfad))
            return null;

        return pfad.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? pfad : pfad + ".pdf";
    }
}
