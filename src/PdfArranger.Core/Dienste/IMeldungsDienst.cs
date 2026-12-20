namespace PdfArranger.Core.Dienste;

public interface IMeldungsDienst
{
    /// <summary>Kurze Information, z. B. „3 leere Blätter übersprungen“ (Statuszeile).</summary>
    void Informieren(string text);

    /// <summary>Fehlermeldung, z. B. mit Dateiname einer defekten PDF.</summary>
    void FehlerMelden(string text);

    /// <summary>Rückfrage vor dem Überschreiben; true = überschreiben.</summary>
    Task<bool> UeberschreibenBestaetigenAsync(string zieldatei, CancellationToken ct = default);
}
