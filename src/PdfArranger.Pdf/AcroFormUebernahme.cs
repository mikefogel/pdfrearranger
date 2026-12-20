using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;

namespace PdfArranger.Pdf;

/// <summary>
/// Legt das AcroForm-Wörterbuch der Zieldatei an: Feldliste aus den importierten Widget-Annotationen,
/// Standard-Darstellung (/DA) und Ressourcen (/DR) aus der ersten Quelle mit Formular.
/// </summary>
internal static class AcroFormUebernahme
{
    public static void Anwenden(PdfDocument ziel, IReadOnlyList<PdfDocument> quellen)
    {
        var wurzeln = new List<PdfDictionary>();
        foreach (var seite in ziel.Pages.Cast<PdfPage>())
        {
            if (seite.Elements.GetArray("/Annots") is not { } annots) continue;
            foreach (var eintrag in annots.Elements)
            {
                if (Aufloesen(eintrag) is not { } annot) continue;
                if (annot.Elements.GetName("/Subtype") != "/Widget") continue;
                var wurzel = annot;
                while (wurzel.Elements.GetDictionary("/Parent") is { } eltern) wurzel = eltern;
                if (!wurzeln.Any(w => ReferenceEquals(w, wurzel))) wurzeln.Add(wurzel);
            }
        }
        if (wurzeln.Count == 0) return;

        var felder = new PdfArray(ziel);
        foreach (var w in wurzeln)
            if (w.Reference is { } r) felder.Elements.Add(r);

        var form = new PdfDictionary(ziel);
        form.Elements["/Fields"] = felder;

        var quellForm = quellen.Select(q => q.Internals.Catalog.Elements.GetDictionary("/AcroForm"))
            .FirstOrDefault(f => f is not null);
        if (quellForm is not null)
        {
            if (quellForm.Elements.GetString("/DA") is { Length: > 0 } da) form.Elements.SetString("/DA", da);
            if (quellForm.Elements.GetDictionary("/DR") is { } dr)
                form.Elements["/DR"] = (PdfItem?)Kopiere(dr, ziel, []) ?? new PdfDictionary(ziel);
        }
        if (quellen.Any(q => q.Internals.Catalog.Elements.GetDictionary("/AcroForm")?.Elements.GetBoolean("/NeedAppearances") == true))
            form.Elements.SetBoolean("/NeedAppearances", true);

        ziel.Internals.Catalog.Elements["/AcroForm"] = form;
    }

    private static PdfDictionary? Aufloesen(PdfItem eintrag) => eintrag switch
    {
        PdfReference r => r.Value as PdfDictionary,
        PdfDictionary d => d,
        _ => null,
    };

    /// <summary>Tiefe Kopie eines Objekts in das Zieldokument; indirekte Objekte werden einmalig kopiert.</summary>
    private static PdfItem? Kopiere(PdfItem? item, PdfDocument ziel, Dictionary<PdfObject, PdfReference> bekannt)
    {
        switch (item)
        {
            case PdfReference r when r.Value is { } wert:
                if (bekannt.TryGetValue(wert, out var vorhanden)) return vorhanden;
                var kopie = KopiereObjekt(wert, ziel, bekannt, indirekt: true);
                return (kopie as PdfObject)?.Reference;
            case PdfReference:
                return null;
            case PdfObject o:
                return KopiereObjekt(o, ziel, bekannt, indirekt: false);
            default:
                return item; // einfache Werte (Zahl, Name, Text, Boolean) sind unveränderlich
        }
    }

    private static PdfItem? KopiereObjekt(PdfObject o, PdfDocument ziel, Dictionary<PdfObject, PdfReference> bekannt, bool indirekt)
    {
        PdfObject neu;
        switch (o)
        {
            case PdfDictionary d:
                var nd = new PdfDictionary(ziel);
                if (indirekt) { ziel.Internals.AddObject(nd); bekannt[o] = nd.Reference!; }
                foreach (var kv in d.Elements)
                    if (Kopiere(kv.Value, ziel, bekannt) is { } v) nd.Elements[kv.Key] = v;
                if (d.Stream is { } s) nd.CreateStream(s.Value);
                neu = nd;
                break;
            case PdfArray a:
                var na = new PdfArray(ziel);
                if (indirekt) { ziel.Internals.AddObject(na); bekannt[o] = na.Reference!; }
                foreach (var e in a.Elements)
                    if (Kopiere(e, ziel, bekannt) is { } v) na.Elements.Add(v);
                neu = na;
                break;
            default:
                return null;
        }
        return neu;
    }
}
