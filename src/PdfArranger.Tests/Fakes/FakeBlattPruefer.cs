using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Fakes;

public sealed class FakeBlattPruefer : IBlattPruefer
{
    private readonly HashSet<(string Pfad, int Seite)> _leer = [];
    private readonly Dictionary<string, PdfFehlerGrund> _fehler = new(StringComparer.Ordinal);

    public FakeBlattPruefer MitLeerblatt(string pfad, int seite)
    {
        _leer.Add((pfad, seite));
        return this;
    }

    public FakeBlattPruefer MitFehler(string pfad, PdfFehlerGrund grund)
    {
        _fehler[pfad] = grund;
        return this;
    }

    public Task<bool> IstLeerAsync(string pfad, int seitennummer, CancellationToken ct = default)
    {
        if (_fehler.TryGetValue(pfad, out var grund))
            throw new PdfLeseException(Path.GetFileName(pfad), grund);
        return Task.FromResult(_leer.Contains((pfad, seitennummer)));
    }
}
