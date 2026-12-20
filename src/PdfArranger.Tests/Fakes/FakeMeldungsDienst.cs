using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Fakes;

public sealed class FakeMeldungsDienst : IMeldungsDienst
{
    private readonly List<string> _informationen = [];
    private readonly List<string> _fehler = [];
    private readonly List<string> _rueckfragen = [];

    public IReadOnlyList<string> Informationen => _informationen;

    public IReadOnlyList<string> Fehler => _fehler;

    /// <summary>Zieldateien, bei denen nach dem Überschreiben gefragt wurde.</summary>
    public IReadOnlyList<string> Rueckfragen => _rueckfragen;

    public bool UeberschreibenErlauben { get; set; } = true;

    /// <summary>Anzahlen, zu denen nach dem Löschen gefragt wurde.</summary>
    public List<int> LoeschRueckfragen { get; } = [];

    public bool LoeschenErlauben { get; set; } = true;

    public Task<bool> LoeschenBestaetigenAsync(int anzahl, CancellationToken ct = default)
    {
        LoeschRueckfragen.Add(anzahl);
        return Task.FromResult(LoeschenErlauben);
    }

    public void Informieren(string text) => _informationen.Add(text);

    public void FehlerMelden(string text) => _fehler.Add(text);

    public Task<bool> UeberschreibenBestaetigenAsync(string zieldatei, CancellationToken ct = default)
    {
        _rueckfragen.Add(zieldatei);
        return Task.FromResult(UeberschreibenErlauben);
    }
}
