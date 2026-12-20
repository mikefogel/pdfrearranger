using System.Text;

namespace PdfArranger.Pdf;

/// <summary>
/// PDFsharp überschreibt beim Speichern den Produzenten ("PDFsharp x.y (Original: ...)"). Diese Korrektur ersetzt
/// den Eintrag längenerhaltend (Xref-Offsets bleiben gültig): Der Text steht als PDF-Zeichenkette in Klammern,
/// der Rest wird mit Leerraum zwischen den Token aufgefüllt.
/// </summary>
internal static class ProduzentKorrektur
{
    public static void Anwenden(byte[] pdf, string produzent)
    {
        var marke = "(PDFsharp "u8;
        var start = pdf.AsSpan().IndexOf(marke);
        if (start < 0) return;
        var tiefe = 0;
        var ende = -1;
        for (var i = start; i < pdf.Length; i++)
        {
            if (pdf[i] == (byte)'\\') { i++; continue; }
            if (pdf[i] == (byte)'(') tiefe++;
            else if (pdf[i] == (byte)')' && --tiefe == 0) { ende = i; break; }
        }
        if (ende < 0) return;
        var neu = Encoding.ASCII.GetBytes($"({produzent})");
        if (neu.Length > ende - start + 1) return;
        pdf.AsSpan(start, ende - start + 1).Fill((byte)' ');
        neu.CopyTo(pdf, start);
    }
}
