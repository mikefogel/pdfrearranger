using PdfArranger.App.Logik;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>Kontextmenü-Anforderung für ein einzelnes Blatt (Entfernen).</summary>
public sealed class KachelEntfernenEventArgs(BlattId id) : EventArgs
{
    public BlattId Id { get; } = id;
}

/// <summary>Kontextmenü-Anforderung: ein einzelnes Blatt drehen.</summary>
public sealed class KachelDrehenEventArgs(BlattId id, bool nachLinks) : EventArgs
{
    public BlattId Id { get; } = id;

    public bool NachLinks { get; } = nachLinks;
}

public sealed partial class HauptansichtViewModel
{
    /// <summary>Kontextmenü „Entfernen“ auf einer Kachel.</summary>
    public event EventHandler<KachelEntfernenEventArgs>? KachelEntfernenAngefordert;

    /// <summary>Kontextmenü „Nach links/rechts drehen“ auf einer Kachel.</summary>
    public event EventHandler<KachelDrehenEventArgs>? KachelDrehenAngefordert;

    /// <summary>Kachel mit dem Tastaturfokus (null, solange keine fokussiert wurde).</summary>
    public BlattId? FokusId { get; set; }

    /// <summary>Meldet einen Klick bzw. eine Tastenbetätigung (Leertaste/Enter, Shift+Pfeil) auf eine Kachel.</summary>
    public void KachelAktivieren(KachelViewModel? kachel, KlickModus modus)
    {
        if (kachel is not null)
            KachelGeklickt?.Invoke(this, new KachelKlickEventArgs(kachel.Id, modus));
    }

    public void KachelEntfernen(KachelViewModel? kachel)
    {
        if (kachel is not null)
            KachelEntfernenAngefordert?.Invoke(this, new KachelEntfernenEventArgs(kachel.Id));
    }

    public void KachelDrehen(KachelViewModel? kachel, bool nachLinks)
    {
        if (kachel is not null)
            KachelDrehenAngefordert?.Invoke(this, new KachelDrehenEventArgs(kachel.Id, nachLinks));
    }

    /// <summary>Kachel, auf die der Fokus bei der Taste wandert; null, wenn es keine Kacheln gibt.</summary>
    public KachelViewModel? FokusZiel(BlattId? aktuell, int spalten, RasterRichtung richtung)
    {
        var index = aktuell is { } id ? IndexDerKachel(id) : -1;
        return RasterNavigation.Ziel(index, Kacheln.Count, spalten, richtung) is { } ziel ? Kacheln[ziel] : null;
    }

    private int IndexDerKachel(BlattId id)
    {
        for (var i = 0; i < Kacheln.Count; i++)
            if (Kacheln[i].Id == id)
                return i;
        return -1;
    }
}
