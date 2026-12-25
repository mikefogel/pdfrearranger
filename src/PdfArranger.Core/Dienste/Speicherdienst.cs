using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Dienste;

/// <summary>
/// Speicher-Ablauf. Die Überschreib-Rückfrage stellt dieser Dienst über <see cref="IMeldungsDienst"/>
/// (genau einmal, vor dem Schreiben); der Speichern-Dialog (<see cref="IDateiDialogDienst"/>) darf selbst
/// NICHT nach dem Überschreiben fragen, sonst erschiene die Rückfrage doppelt.
/// </summary>
public sealed class Speicherdienst(
    IPdfSchreibdienst schreibdienst,
    IDateiDialogDienst dateiDialog,
    IMeldungsDienst meldungen,
    IEinstellungenDienst einstellungen,
    Func<string, bool>? dateiExistiert = null) : ISpeicherDienst
{
    private readonly IPdfSchreibdienst _schreibdienst = schreibdienst ?? throw new ArgumentNullException(nameof(schreibdienst));
    private readonly IDateiDialogDienst _dateiDialog = dateiDialog ?? throw new ArgumentNullException(nameof(dateiDialog));
    private readonly IMeldungsDienst _meldungen = meldungen ?? throw new ArgumentNullException(nameof(meldungen));
    private readonly IEinstellungenDienst _einstellungen = einstellungen ?? throw new ArgumentNullException(nameof(einstellungen));
    private readonly Func<string, bool> _dateiExistiert = dateiExistiert ?? File.Exists;

    public bool KannSpeichern(Sammlung sammlung)
    {
        ArgumentNullException.ThrowIfNull(sammlung);
        return sammlung.AnzahlMarkiert > 0;
    }

    public async Task<SpeicherErgebnis> SpeichernAsync(Sammlung sammlung, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(sammlung);
        if (!KannSpeichern(sammlung))
            return new SpeicherErgebnis(SpeicherStatus.NichtMoeglich);

        var aktuell = await _einstellungen.LadenAsync(ct);
        var auswahl = await _dateiDialog.ZielDateiWaehlenAsync(aktuell.GespeicherteEntfernen, ct);
        if (auswahl is null)
            return new SpeicherErgebnis(SpeicherStatus.Abgebrochen);

        if (IstGeladeneQuelle(sammlung, auswahl.Zieldatei))
        {
            _meldungen.FehlerMelden("Die Datei ist eine geladene Quelle und wird nicht überschrieben. Bitte anderen Namen wählen.");
            return new SpeicherErgebnis(SpeicherStatus.Fehlgeschlagen);
        }

        await _einstellungen.SpeichernAsync(aktuell with { GespeicherteEntfernen = auswahl.GespeicherteEntfernen }, ct);

        if (_dateiExistiert(auswahl.Zieldatei) && !await _meldungen.UeberschreibenBestaetigenAsync(auswahl.Zieldatei, ct))
            return new SpeicherErgebnis(SpeicherStatus.Abgebrochen);

        var blaetter = sammlung.MarkierteBlaetter;
        try
        {
            await _schreibdienst.SchreibeAsync(auswahl.Zieldatei, blaetter, ct);
        }
        catch (Exception ex) when (ex is PdfSchreibException or PdfLeseException)
        {
            _meldungen.FehlerMelden($"Speichern fehlgeschlagen: {ex.Message}");
            return new SpeicherErgebnis(SpeicherStatus.Fehlgeschlagen);
        }

        if (auswahl.GespeicherteEntfernen)
        {
            var bearbeitung = new Bearbeitung(sammlung);
            foreach (var blatt in blaetter)
                bearbeitung.Entfernen(blatt.Id);
        }

        _meldungen.Informieren(blaetter.Count == 1 ? "1 Blatt gespeichert" : $"{blaetter.Count} Blätter gespeichert");
        return new SpeicherErgebnis(SpeicherStatus.Gespeichert, auswahl.Zieldatei, blaetter.Count, auswahl.GespeicherteEntfernen);
    }

    private static bool IstGeladeneQuelle(Sammlung sammlung, string zieldatei)
    {
        var vergleich = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var ziel = Path.GetFullPath(zieldatei);
        return sammlung.Blaetter.Any(b => string.Equals(Path.GetFullPath(b.Quelldatei), ziel, vergleich));
    }
}
