namespace PdfArranger.Core.Modell;

/// <summary>
/// Sitzungszustand: alle geladenen Blätter in Spaltenreihenfolge plus Markierungen.
/// Die Markierungsnummer ergibt sich aus der Position unter den markierten Blättern in Spaltenreihenfolge.
/// Regeln zum Markieren/Umsortieren (AP4-AP6) bauen auf diesen Grundoperationen auf.
/// </summary>
public sealed class Sammlung
{
    private readonly List<Blatt> _blaetter = [];
    private readonly HashSet<BlattId> _markiert = [];

    /// <summary>Alle Blätter in Spaltenreihenfolge.</summary>
    public IReadOnlyList<Blatt> Blaetter => _blaetter;

    /// <summary>Markierte Blätter in Spaltenreihenfolge (= Speicherreihenfolge).</summary>
    public IReadOnlyList<Blatt> MarkierteBlaetter => _blaetter.Where(b => _markiert.Contains(b.Id)).ToList();

    public int Anzahl => _blaetter.Count;

    public int AnzahlMarkiert => _markiert.Count;

    /// <summary>Hängt ein Blatt am Ende an (neu geladene Blätter erscheinen hinten, unmarkiert).</summary>
    public void Hinzufuegen(Blatt blatt)
    {
        ArgumentNullException.ThrowIfNull(blatt);
        if (Enthaelt(blatt.Id))
            throw new InvalidOperationException($"Blatt {blatt.Id} ist bereits enthalten.");
        _blaetter.Add(blatt);
    }

    public bool Enthaelt(BlattId id) => _blaetter.Exists(b => b.Id == id);

    public int IndexVon(BlattId id)
    {
        var index = _blaetter.FindIndex(b => b.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException($"Blatt {id} ist nicht enthalten.");
    }

    public bool IstMarkiert(BlattId id) => _markiert.Contains(id);

    public void Markieren(BlattId id)
    {
        IndexVon(id);
        _markiert.Add(id);
    }

    public void MarkierungAufheben(BlattId id) => _markiert.Remove(id);

    public void AlleMarkierungenAufheben() => _markiert.Clear();

    /// <summary>Markierungsnummer (ab 1) oder null, wenn das Blatt nicht markiert ist.</summary>
    public int? MarkierungsNummer(BlattId id)
    {
        if (!_markiert.Contains(id))
            return null;
        var nummer = 0;
        foreach (var blatt in _blaetter)
        {
            if (_markiert.Contains(blatt.Id))
                nummer++;
            if (blatt.Id == id)
                return nummer;
        }
        return null;
    }
}
