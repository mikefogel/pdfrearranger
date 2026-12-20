using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Logik;

/// <summary>
/// Drehen und Löschen auf einer <see cref="Sammlung"/> (siehe spec/hauptansicht.md, spec/sammelspalte.md).
/// Der Shift-Anker der <see cref="Markierung"/> wird ungültig, sobald sein Blatt fehlt oder entmarkiert ist.
/// </summary>
public sealed class Bearbeitung
{
    private readonly Sammlung _sammlung;

    public Bearbeitung(Sammlung sammlung)
    {
        _sammlung = sammlung ?? throw new ArgumentNullException(nameof(sammlung));
    }

    public void NachLinksDrehen(BlattId id) => Drehen(id, b => b.NachLinksGedreht());

    public void NachRechtsDrehen(BlattId id) => Drehen(id, b => b.NachRechtsGedreht());

    public void MarkierteNachLinksDrehen() => MarkierteDrehen(b => b.NachLinksGedreht());

    public void MarkierteNachRechtsDrehen() => MarkierteDrehen(b => b.NachRechtsGedreht());

    /// <summary>Entf-Taste: löscht alle markierten Blätter.</summary>
    /// <returns>Anzahl gelöschter Blätter.</returns>
    public int MarkierteLoeschen()
    {
        var ids = _sammlung.MarkierteBlaetter.Select(b => b.Id).ToList();
        foreach (var id in ids)
            _sammlung.Entfernen(id);
        return ids.Count;
    }

    /// <summary>Rechtsklick „Entfernen“: löscht nur dieses Blatt, unabhängig von der Markierung.</summary>
    /// <returns>true, wenn das Blatt vorhanden war.</returns>
    public bool Entfernen(BlattId id) => _sammlung.Entfernen(id);

    private void Drehen(BlattId id, Func<Blatt, Blatt> drehung) =>
        _sammlung.Ersetzen(drehung(_sammlung.Blaetter[_sammlung.IndexVon(id)]));

    private void MarkierteDrehen(Func<Blatt, Blatt> drehung)
    {
        foreach (var blatt in _sammlung.MarkierteBlaetter)
            _sammlung.Ersetzen(drehung(blatt));
    }
}
