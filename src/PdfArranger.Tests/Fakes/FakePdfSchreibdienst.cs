using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.Tests.Fakes;

public sealed class FakePdfSchreibdienst : IPdfSchreibdienst
{
    private readonly List<(string Zieldatei, IReadOnlyList<Blatt> Blaetter)> _aufrufe = [];

    public IReadOnlyList<(string Zieldatei, IReadOnlyList<Blatt> Blaetter)> Aufrufe => _aufrufe;

    /// <summary>Wenn gesetzt, scheitert jeder Aufruf mit <see cref="PdfSchreibException"/>.</summary>
    public string? FehlerMeldung { get; set; }

    public Task SchreibeAsync(string zieldatei, IReadOnlyList<Blatt> blaetter, CancellationToken ct = default)
    {
        if (FehlerMeldung is { } meldung)
            throw new PdfSchreibException(zieldatei, meldung);
        _aufrufe.Add((zieldatei, blaetter.ToList()));
        return Task.CompletedTask;
    }
}
