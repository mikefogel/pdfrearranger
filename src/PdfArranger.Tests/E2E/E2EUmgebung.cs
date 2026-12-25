using PdfArranger.Core.Dienste;
using PdfArranger.Core.Logik;
using PdfArranger.Core.Modell;
using PdfArranger.Pdf;
using PdfArranger.Tests.Fakes;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfArranger.Tests.E2E;

/// <summary>
/// Echte Kette ohne UI: Ladedienst (PDFium + PdfiumBlattPruefer) -> Sammlung/Markierung/Bearbeitung ->
/// Speicherdienst (PdfSharpSchreibdienst). Nur Dialog, Meldungen und Einstellungen sind Fakes (Systemgrenze zur UI).
/// Testdaten entstehen prozedural in einem temporären Ordner.
/// </summary>
public sealed class E2EUmgebung : IDisposable
{
    public string Ordner { get; } = Directory.CreateTempSubdirectory("pdfarranger-e2e-").FullName;

    public FakeMeldungsDienst Meldungen { get; } = new();
    public FakeDateiDialogDienst Dialog { get; } = new();
    public FakeEinstellungenDienst Einstellungen { get; } = new();
    public Sammlung Sammlung { get; } = new();
    public Markierung Markierung { get; }
    public Bearbeitung Bearbeitung { get; }
    public ILadedienst Lader { get; }
    public ISpeicherDienst Speicher { get; }
    public PdfiumLesedienst Lesedienst { get; } = new();

    public E2EUmgebung()
    {
        Markierung = new Markierung(Sammlung);
        Bearbeitung = new Bearbeitung(Sammlung);
        Lader = new Ladedienst(Lesedienst, new PdfiumBlattPruefer(Lesedienst), Meldungen);
        Speicher = new Speicherdienst(new PdfSharpSchreibdienst(), Dialog, Meldungen, Einstellungen);
    }

    public void Dispose() => Directory.Delete(Ordner, recursive: true);

    public string Pfad(string name) => Path.Combine(Ordner, name);

    public string Ablegen(string name, byte[] inhalt)
    {
        var pfad = Pfad(name);
        File.WriteAllBytes(pfad, inhalt);
        return pfad;
    }

    public Task<LadeErgebnis> Laden(params string[] pfade) => Lader.LadeAsync(Sammlung, pfade);

    /// <summary>Blatt der Sammlung (Spaltenreihenfolge) zu Datei und Seite.</summary>
    public Blatt Blatt(string datei, int seite) =>
        Sammlung.Blaetter.First(b => b.Quelldatei == datei && b.Seitennummer == seite);

    /// <summary>Speichert (Dialog liefert <paramref name="ziel"/>) und gibt das Ergebnis zurück.</summary>
    public Task<SpeicherErgebnis> Speichern(string ziel, bool? entfernen = null)
    {
        Dialog.Zieldatei = ziel;
        Dialog.GespeicherteEntfernen = entfernen;
        return Speicher.SpeichernAsync(Sammlung);
    }

    public static PdfDocument Oeffnen(string pfad) => PdfReader.Open(pfad, PdfDocumentOpenMode.Import);

    /// <summary>Breiten der Ausgabeseiten (Kennung der Quellseiten, siehe <see cref="Pdfs.Seite"/>).</summary>
    public static int[] Breiten(string pfad)
    {
        using var doc = Oeffnen(pfad);
        return doc.Pages.Cast<PdfPage>().Select(p => (int)Math.Round(p.Width.Point)).ToArray();
    }

    public static int[] Rotationen(string pfad)
    {
        using var doc = Oeffnen(pfad);
        return doc.Pages.Cast<PdfPage>().Select(p => p.Rotate).ToArray();
    }
}

/// <summary>Prozedurale Test-PDFs mit PDFsharp. Jede Seite trägt ihre Kennung als Seitenbreite.</summary>
internal static class Pdfs
{
    /// <summary>Beschreibung einer Seite: Kennung (= Breite in pt), Quell-Rotation, leer oder mit Inhalt.</summary>
    public sealed record Seite(int Kennung, int Rotation = 0, bool Leer = false);

    public static Seite Inhalt(int kennung, int rotation = 0) => new(kennung, rotation);

    public static Seite Leer(int kennung) => new(kennung, 0, true);

    public static byte[] Bauen(IEnumerable<Seite> seiten, Action<PdfDocumentInformation>? info = null)
    {
        using var doc = new PdfDocument();
        info?.Invoke(doc.Info);
        foreach (var s in seiten)
        {
            var seite = doc.AddPage();
            seite.Width = XUnit.FromPoint(s.Kennung);
            seite.Height = XUnit.FromPoint(300);
            seite.Rotate = s.Rotation;
            if (s.Leer)
                continue;
            using var gfx = XGraphics.FromPdfPage(seite);
            gfx.DrawRectangle(XBrushes.Black, 10, 10, 80, 60);
        }
        using var ms = new MemoryStream();
        doc.Save(ms, closeStream: false);
        return ms.ToArray();
    }

    /// <summary>Seiten mit den Kennungen aus <paramref name="kennungen"/>, alle mit Inhalt.</summary>
    public static byte[] Mit(params int[] kennungen) => Bauen(kennungen.Select(k => Inhalt(k)));
}
