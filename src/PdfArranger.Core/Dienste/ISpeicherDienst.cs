using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Dienste;

public enum SpeicherStatus
{
    /// <summary>Keine Markierung: Speichern ist nicht möglich, nichts wurde angezeigt oder geändert.</summary>
    NichtMoeglich,

    /// <summary>Abbruch im Dialog oder Überschreiben abgelehnt: nichts ist passiert.</summary>
    Abgebrochen,

    Gespeichert,

    /// <summary>Lesen oder Schreiben ist gescheitert; Sammlung unverändert, Fehlermeldung wurde ausgegeben.</summary>
    Fehlgeschlagen,
}

/// <param name="Status">Ausgang des Vorgangs.</param>
/// <param name="Zieldatei">Zieldatei bei <see cref="SpeicherStatus.Gespeichert"/>, sonst null.</param>
/// <param name="GespeicherteBlaetter">Anzahl geschriebener Blätter (0, wenn nicht gespeichert).</param>
/// <param name="AusSammlungEntfernt">true, wenn die gespeicherten Blätter aus der Sammlung entfernt wurden.</param>
public sealed record SpeicherErgebnis(
    SpeicherStatus Status, string? Zieldatei = null, int GespeicherteBlaetter = 0, bool AusSammlungEntfernt = false);

public interface ISpeicherDienst
{
    /// <summary>Entspricht dem Menüzustand „Markierte Blätter speichern…“: nur mit mindestens einer Markierung möglich.</summary>
    bool KannSpeichern(Sammlung sammlung);

    /// <summary>
    /// Speichert die markierten Blätter in Spaltenreihenfolge (siehe spec/speichern.md). Nur bei Erfolg und aktivierter
    /// Option werden die Blätter aus der Sammlung entfernt. Fehler werden über <see cref="IMeldungsDienst"/> gemeldet;
    /// bei Abbruch des Tokens wird <see cref="OperationCanceledException"/> geworfen (Sammlung unverändert).
    /// </summary>
    Task<SpeicherErgebnis> SpeichernAsync(Sammlung sammlung, CancellationToken ct = default);
}
