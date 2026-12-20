using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Fakes;

/// <summary>Hält Einstellungen im Speicher; ohne vorheriges Speichern gilt der Erststart-Standard.</summary>
public sealed class FakeEinstellungenDienst : IEinstellungenDienst
{
    private Einstellungen? _gespeichert;

    public int Speichervorgaenge { get; private set; }

    public Task<Einstellungen> LadenAsync(CancellationToken ct = default) =>
        Task.FromResult(_gespeichert ?? Einstellungen.Standard);

    public Task SpeichernAsync(Einstellungen einstellungen, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(einstellungen);
        _gespeichert = einstellungen;
        Speichervorgaenge++;
        return Task.CompletedTask;
    }
}
