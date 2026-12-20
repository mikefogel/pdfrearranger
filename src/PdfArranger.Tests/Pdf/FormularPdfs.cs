using System.Globalization;
using System.Text;

namespace PdfArranger.Tests.Pdf;

/// <summary>Erzeugt Test-PDFs mit Formularfeldern, Lesezeichen, Metadaten und Quell-Rotation.</summary>
internal static class FormularPdfs
{
    /// <summary>Eine Seite je Eintrag (Seitenrotation); die erste Seite trägt ein Textfeld, das Dokument ein Lesezeichen.</summary>
    public static byte[] Bauen(string feldname, string feldwert, int[] rotationen,
        IReadOnlyDictionary<string, string>? info = null)
    {
        var seiten = rotationen.Length;
        // 1 Katalog, 2 Seiten, 3..(2+seiten) Seiten, danach Inhalt, dann Feld, Schrift, Gliederung, Eintrag, Info
        var inhalt0 = 3 + seiten;
        var feld = inhalt0 + seiten;
        var schrift = feld + 1;
        var gliederung = feld + 2;
        var eintrag = feld + 3;
        var infoNr = feld + 4;

        var o = new List<string>
        {
            $"<< /Type /Catalog /Pages 2 0 R /Outlines {gliederung} 0 R /AcroForm << /Fields [{feld} 0 R] /DA (/Helv 0 Tf 0 g) /DR << /Font << /Helv {schrift} 0 R >> >> >> >>",
            $"<< /Type /Pages /Kids [{string.Join(" ", Enumerable.Range(0, seiten).Select(i => $"{3 + i} 0 R"))}] /Count {seiten} >>",
        };
        for (var i = 0; i < seiten; i++)
        {
            var annots = i == 0 ? $" /Annots [{feld} 0 R]" : "";
            o.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 300] /Rotate {rotationen[i]} /Contents {inhalt0 + i} 0 R{annots} >>");
        }
        const string inhalt = "0 0 0 rg 10 10 80 40 re f";
        for (var i = 0; i < seiten; i++)
            o.Add($"<< /Length {inhalt.Length} >>\nstream\n{inhalt}\nendstream");
        o.Add($"<< /Type /Annot /Subtype /Widget /FT /Tx /T ({feldname}) /V ({feldwert}) /Rect [10 100 150 120] /P 3 0 R /F 4 /DA (/Helv 12 Tf 0 g) >>");
        o.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        o.Add($"<< /Type /Outlines /First {eintrag} 0 R /Last {eintrag} 0 R /Count 1 >>");
        o.Add($"<< /Title (Kapitel) /Parent {gliederung} 0 R /Dest [3 0 R /Fit] >>");
        var infoText = string.Concat((info ?? new Dictionary<string, string>()).Select(kv => $"/{kv.Key} ({kv.Value}) "));
        o.Add($"<< {infoText}>>");

        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < o.Count; i++)
        {
            offsets.Add(sb.Length);
            sb.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{o[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append(CultureInfo.InvariantCulture, $"xref\n0 {o.Count + 1}\n0000000000 65535 f \n");
        foreach (var off in offsets) sb.Append(CultureInfo.InvariantCulture, $"{off:D10} 00000 n \n");
        sb.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {o.Count + 1} /Root 1 0 R /Info {infoNr} 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }
}
