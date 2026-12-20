using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Logik;

/// <summary>
/// Markierungsregeln der Hauptansicht (siehe spec/hauptansicht.md) auf einer <see cref="Sammlung"/>.
/// Hält den Anker (zuletzt markiertes Blatt) für Shift+Klick. Die Nummern liefert die Sammlung
/// (Position unter den Markierten in Spaltenreihenfolge, dadurch rücken sie automatisch nach).
/// </summary>
public sealed class Markierung
{
    private readonly Sammlung _sammlung;
    private BlattId? _anker;

    public Markierung(Sammlung sammlung)
    {
        _sammlung = sammlung ?? throw new ArgumentNullException(nameof(sammlung));
    }

    /// <summary>Anker für Shift+Klick; null, wenn keiner existiert.</summary>
    public BlattId? Anker => _anker is { } a && _sammlung.Enthaelt(a) && _sammlung.IstMarkiert(a) ? a : null;

    public bool HatAnker => Anker is not null;

    /// <summary>Klick: markiert das Blatt bzw. hebt die Markierung bei erneutem Klick auf.</summary>
    public void Klick(BlattId id)
    {
        if (_sammlung.IstMarkiert(id))
        {
            _sammlung.MarkierungAufheben(id);
            return;
        }
        _sammlung.Markieren(id);
        _anker = id;
    }

    /// <summary>Strg+Klick: markiert einzelne Blätter bzw. hebt sie einzeln auf (wie Klick).</summary>
    public void StrgKlick(BlattId id) => Klick(id);

    /// <summary>
    /// Shift+Klick: markiert den Bereich vom Anker bis zum angeklickten Blatt (beide inklusive) in
    /// Reihenfolge der Ansicht. Ohne Anker ohne Wirkung. Das angeklickte Blatt wird neuer Anker.
    /// </summary>
    /// <returns>true, wenn der Klick wirksam war.</returns>
    public bool ShiftKlick(BlattId id)
    {
        if (Anker is not { } anker)
            return false;

        var ansicht = _sammlung.Hauptansicht;
        var von = _sammlung.HauptansichtIndexVon(anker);
        var bis = _sammlung.HauptansichtIndexVon(id);
        for (var i = Math.Min(von, bis); i <= Math.Max(von, bis); i++)
        {
            var blattId = ansicht[i].Id;
            if (!_sammlung.IstMarkiert(blattId))
                _sammlung.Markieren(blattId);
            else
                _sammlung.AnEndeDesMarkiertenBlocksSchieben(blattId);
        }
        _anker = id;
        return true;
    }

    /// <summary>Markiert alle Blätter in Reihenfolge der Ansicht; bereits Markierte behalten ihre Position.</summary>
    public void AlleMarkieren()
    {
        var ansicht = _sammlung.Hauptansicht;
        foreach (var blatt in ansicht)
        {
            if (!_sammlung.IstMarkiert(blatt.Id))
                _sammlung.Markieren(blatt.Id);
        }
        if (ansicht.Count > 0)
            _anker = ansicht[^1].Id;
    }

    public void MarkierungAufheben()
    {
        _sammlung.AlleMarkierungenAufheben();
        _anker = null;
    }
}
