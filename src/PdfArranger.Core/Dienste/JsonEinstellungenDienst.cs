using System.Text.Json;

namespace PdfArranger.Core.Dienste;

/// <summary>Speichert <see cref="Einstellungen"/> als JSON-Datei; robust gegen fehlende oder defekte Dateien.</summary>
public sealed class JsonEinstellungenDienst(IEinstellungenOrt ort) : IEinstellungenDienst
{
    private const string SchluesselEntfernen = "gespeicherteEntfernen";
    private const string SchluesselZoom = "zoomProzent";
    private const string SchluesselBreite = "sammelspalteBreite";

    private readonly string _pfad = ort?.DateiPfad ?? throw new ArgumentNullException(nameof(ort));
    private readonly SemaphoreSlim _sperre = new(1, 1);

    public async Task<Einstellungen> LadenAsync(CancellationToken ct = default)
    {
        await _sperre.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_pfad)) return Einstellungen.Standard;
            var json = await File.ReadAllTextAsync(_pfad, ct).ConfigureAwait(false);
            return Lesen(json);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Einstellungen.Standard;
        }
        finally { _sperre.Release(); }
    }

    public async Task SpeichernAsync(Einstellungen einstellungen, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(einstellungen);
        await _sperre.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var ordner = Path.GetDirectoryName(_pfad);
            if (!string.IsNullOrEmpty(ordner)) Directory.CreateDirectory(ordner);

            var json = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                [SchluesselEntfernen] = einstellungen.GespeicherteEntfernen,
                [SchluesselZoom] = einstellungen.ZoomProzent,
                [SchluesselBreite] = einstellungen.SammelspalteBreite,
            }, new JsonSerializerOptions { WriteIndented = true });

            // Atomar: erst in Temp-Datei schreiben, dann ersetzen.
            var temp = _pfad + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temp, json, ct).ConfigureAwait(false);
                File.Move(temp, _pfad, overwrite: true);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
        finally { _sperre.Release(); }
    }

    private static Einstellungen Lesen(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Einstellungen.Standard;
        try
        {
            using var dokument = JsonDocument.Parse(json);
            var wurzel = dokument.RootElement;
            if (wurzel.ValueKind != JsonValueKind.Object) return Einstellungen.Standard;

            var entfernen = Einstellungen.Standard.GespeicherteEntfernen;
            if (wurzel.TryGetProperty(SchluesselEntfernen, out var e)
                && e.ValueKind is JsonValueKind.True or JsonValueKind.False)
                entfernen = e.GetBoolean();

            var zoom = Einstellungen.ZoomStandard;
            if (wurzel.TryGetProperty(SchluesselZoom, out var z)
                && z.ValueKind == JsonValueKind.Number
                && z.TryGetInt32(out var wert)
                && Einstellungen.IstGueltigerZoom(wert))
                zoom = wert;

            var breite = Einstellungen.SammelspalteBreiteStandard;
            if (wurzel.TryGetProperty(SchluesselBreite, out var b)
                && b.ValueKind == JsonValueKind.Number
                && b.TryGetDouble(out var breitenWert)
                && double.IsFinite(breitenWert))
                breite = (int)Math.Round(Math.Clamp(breitenWert, 0, int.MaxValue));

            return new Einstellungen { GespeicherteEntfernen = entfernen, ZoomProzent = zoom, SammelspalteBreite = breite };
        }
        catch (JsonException)
        {
            return Einstellungen.Standard;
        }
    }
}
