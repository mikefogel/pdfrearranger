namespace PdfArranger.Core.Dienste;

/// <summary>Ergebnis des Speichern-Dialogs.</summary>
public sealed record SpeicherAuswahl(string Zieldatei, bool GespeicherteEntfernen)
{
    public string Zieldatei { get; } = !string.IsNullOrWhiteSpace(Zieldatei)
        ? Zieldatei : throw new ArgumentException("Zieldatei fehlt.", nameof(Zieldatei));
}

public interface IDateiDialogDienst
{
    /// <summary>Dateidialog mit Mehrfachauswahl; leere Liste bei Abbruch.</summary>
    Task<IReadOnlyList<string>> PdfDateienWaehlenAsync(CancellationToken ct = default);

    /// <summary>
    /// Speichern-Dialog mit Kontrollkästchen „Gespeicherte Blätter aus der Gesamtauswahl entfernen“
    /// (vorbelegt mit <paramref name="entfernenVorbelegt"/>). <c>null</c> bei Abbruch.
    /// </summary>
    Task<SpeicherAuswahl?> ZielDateiWaehlenAsync(bool entfernenVorbelegt, CancellationToken ct = default);
}
