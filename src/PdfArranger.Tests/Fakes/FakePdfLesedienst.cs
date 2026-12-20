using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Fakes;

public sealed class FakePdfLesedienst : IPdfLesedienst
{
    private readonly Dictionary<string, (int Seiten, PdfFehlerGrund? Fehler)> _dateien = new(StringComparer.Ordinal);

    public FakePdfLesedienst MitPdf(string pfad, int seiten)
    {
        _dateien[pfad] = (seiten, null);
        return this;
    }

    public FakePdfLesedienst MitFehler(string pfad, PdfFehlerGrund grund)
    {
        _dateien[pfad] = (0, grund);
        return this;
    }

    public Task<int> LeseSeitenzahlAsync(string pfad, CancellationToken ct = default) =>
        Task.FromResult(Hole(pfad).Seiten);

    public Task<Bilddaten> RendereSeiteAsync(string pfad, int seitennummer, int zielbreite, CancellationToken ct = default)
    {
        var (seiten, _) = Hole(pfad);
        ArgumentOutOfRangeException.ThrowIfLessThan(seitennummer, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(seitennummer, seiten);
        ArgumentOutOfRangeException.ThrowIfLessThan(zielbreite, 1);
        var hoehe = Math.Max(1, zielbreite * 297 / 210);
        var pixel = new byte[zielbreite * hoehe * Bilddaten.BytesProPixel];
        Array.Fill(pixel, (byte)255);
        return Task.FromResult(new Bilddaten(zielbreite, hoehe, pixel));
    }

    private (int Seiten, PdfFehlerGrund? Fehler) Hole(string pfad)
    {
        if (!_dateien.TryGetValue(pfad, out var eintrag))
            throw new PdfLeseException(Path.GetFileName(pfad), PdfFehlerGrund.Defekt);
        if (eintrag.Fehler is { } grund)
            throw new PdfLeseException(Path.GetFileName(pfad), grund);
        return eintrag;
    }
}
