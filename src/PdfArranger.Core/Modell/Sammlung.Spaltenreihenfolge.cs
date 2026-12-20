namespace PdfArranger.Core.Modell;

/// <summary>
/// Spaltenreihenfolge (siehe spec/sammelspalte.md): Die Liste der Sammlung ist die Spaltenreihenfolge.
/// Daneben wird die Ladereihenfolge (Hauptansicht) getrennt geführt.
/// </summary>
public sealed partial class Sammlung
{
    private readonly Dictionary<BlattId, long> _ladeposition = [];
    private long _naechsteLadeposition;

    /// <summary>Alle Blätter in Ladereihenfolge (Reihenfolge der Hauptansicht), unabhängig von der Spalte.</summary>
    public IReadOnlyList<Blatt> Hauptansicht =>
        _blaetter.OrderBy(b => _ladeposition[b.Id]).ToList();

    /// <summary>Index in der Hauptansicht (Ladereihenfolge).</summary>
    public int HauptansichtIndexVon(BlattId id)
    {
        IndexVon(id);
        return _blaetter.Count(b => _ladeposition[b.Id] < _ladeposition[id]);
    }

    /// <summary>
    /// Verschiebt ein Blatt manuell (Drag and Drop) so, dass es danach an <paramref name="zielIndex"/>
    /// der Spalte steht. Überschreibt die automatische Reihenfolge.
    /// </summary>
    public void Verschieben(BlattId id, int zielIndex)
    {
        var index = IndexVon(id);
        ArgumentOutOfRangeException.ThrowIfNegative(zielIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(zielIndex, _blaetter.Count);
        var blatt = _blaetter[index];
        _blaetter.RemoveAt(index);
        _blaetter.Insert(zielIndex, blatt);
    }

    private void LadepositionVergeben(BlattId id) => _ladeposition[id] = _naechsteLadeposition++;

    /// <summary>Schiebt ein markiertes Blatt hinter das letzte markierte Blatt der Spalte.</summary>
    public void AnEndeDesMarkiertenBlocksSchieben(BlattId id)
    {
        var blatt = _blaetter[IndexVon(id)];
        _blaetter.Remove(blatt);
        var ziel = _blaetter.FindLastIndex(b => _markiert.Contains(b.Id)) + 1;
        _blaetter.Insert(ziel, blatt);
    }

    private void AnLadepositionZurueckSchieben(BlattId id)
    {
        var blatt = _blaetter[IndexVon(id)];
        _blaetter.Remove(blatt);
        var ziel = _blaetter.FindIndex(b => !_markiert.Contains(b.Id) && _ladeposition[b.Id] > _ladeposition[id]);
        _blaetter.Insert(ziel >= 0 ? ziel : _blaetter.Count, blatt);
    }
}
