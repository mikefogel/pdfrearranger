namespace PdfArranger.Core.Modell;

/// <summary>
/// Sitzungszustand: alle geladenen Blätter in Spaltenreihenfolge plus Markierungen.
/// Die Markierungsnummer ergibt sich aus der Position unter den markierten Blättern in Spaltenreihenfolge.
/// Regeln zum Markieren/Umsortieren (AP4-AP6) bauen auf diesen Grundoperationen auf.
/// </summary>
public sealed partial class Sammlung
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
        LadepositionVergeben(blatt.Id);
    }

    /// <summary>Ersetzt ein Blatt an gleicher Position (gleiche Id); Markierung bleibt erhalten.</summary>
    public void Ersetzen(Blatt neu)
    {
        ArgumentNullException.ThrowIfNull(neu);
        _blaetter[IndexVon(neu.Id)] = neu;
    }

    /// <summary>Entfernt das Blatt samt Markierung; false, wenn es nicht enthalten war.</summary>
    public bool Entfernen(BlattId id)
    {
        var entfernt = _blaetter.RemoveAll(b => b.Id == id) > 0;
        _markiert.Remove(id);
        _ladeposition.Remove(id);
        return entfernt;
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
        if (_markiert.Add(id))
            AnEndeDesMarkiertenBlocksSchieben(id);
    }

    public void MarkierungAufheben(BlattId id)
    {
        if (_markiert.Remove(id))
            AnLadepositionZurueckSchieben(id);
    }

    public void AlleMarkierungenAufheben()
    {
        foreach (var blatt in MarkierteBlaetter)
            MarkierungAufheben(blatt.Id);
    }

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
