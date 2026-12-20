using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.Fakes;

public sealed class FakeSpeicherDienst : ISpeicherDienst
{
    public int Aufrufe { get; private set; }

    /// <summary>Wird bei jedem Aufruf ausgeführt (z. B. um Blätter zu entfernen wie der echte Dienst).</summary>
    public Action<Sammlung>? Aktion { get; set; }

    public Exception? Fehler { get; set; }

    public SpeicherErgebnis Ergebnis { get; set; } = new(SpeicherStatus.Gespeichert);

    public bool KannSpeichern(Sammlung sammlung) => sammlung.AnzahlMarkiert > 0;

    public Task<SpeicherErgebnis> SpeichernAsync(Sammlung sammlung, CancellationToken ct = default)
    {
        Aufrufe++;
        if (Fehler is not null)
            throw Fehler;
        Aktion?.Invoke(sammlung);
        return Task.FromResult(Ergebnis);
    }
}
