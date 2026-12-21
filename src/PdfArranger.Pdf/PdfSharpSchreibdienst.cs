using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfArranger.Pdf;

/// <summary>
/// <see cref="IPdfSchreibdienst"/> auf Basis von PDFsharp (MIT). Seiten werden aus den Quelldateien importiert;
/// Formularfelder (AcroForm) werden anschließend neu am Katalog der Zieldatei angelegt, Lesezeichen entfallen.
/// </summary>
public sealed class PdfSharpSchreibdienst : IPdfSchreibdienst
{
    public const string Produzent = "PDF ReArranger";

    private readonly TimeProvider _zeit;

    public PdfSharpSchreibdienst() : this(TimeProvider.System)
    {
    }

    public PdfSharpSchreibdienst(TimeProvider zeit)
    {
        _zeit = zeit ?? throw new ArgumentNullException(nameof(zeit));
    }

    public Task SchreibeAsync(string zieldatei, IReadOnlyList<Blatt> blaetter, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(zieldatei);
        ArgumentNullException.ThrowIfNull(blaetter);
        if (blaetter.Count == 0)
            throw new ArgumentException("Mindestens ein Blatt ist nötig.", nameof(blaetter));
        return Task.Run(() => Schreibe(zieldatei, blaetter, ct), ct);
    }

    private void Schreibe(string zieldatei, IReadOnlyList<Blatt> blaetter, CancellationToken ct)
    {
        var temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(zieldatei))!, $".{Guid.NewGuid():N}.tmp");
        var quellen = new Dictionary<string, PdfDocument>(StringComparer.Ordinal);
        try
        {
            foreach (var pfad in blaetter.Select(b => b.Quelldatei).Distinct(StringComparer.Ordinal))
                quellen[pfad] = Oeffnen(pfad);

            using var ziel = new PdfDocument();
            foreach (var blatt in blaetter)
            {
                ct.ThrowIfCancellationRequested();
                var quelle = quellen[blatt.Quelldatei];
                if (blatt.Seitennummer > quelle.PageCount)
                    throw new PdfSchreibException(zieldatei,
                        $"Seite {blatt.Seitennummer} fehlt in {Path.GetFileName(blatt.Quelldatei)}.");
                var seite = ziel.AddPage(quelle.Pages[blatt.Seitennummer - 1]);
                seite.Rotate = Drehung.AusGrad(seite.Rotate).Addiere(blatt.Drehung).Grad;
            }

            FormularUebernehmen(ziel, blaetter, quellen);
            MetadatenSetzen(ziel, blaetter, quellen);
            ct.ThrowIfCancellationRequested();
            using (var ms = new MemoryStream())
            {
                ziel.Save(ms, false);
                var bytes = ms.ToArray();
                ProduzentKorrektur.Anwenden(bytes, Produzent);
                File.WriteAllBytes(temp, bytes);
            }
            File.Move(temp, zieldatei, overwrite: true);
        }
        catch (Exception e) when (e is PdfLeseException or PdfSchreibException or OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            throw new PdfSchreibException(zieldatei, "Die PDF-Datei konnte nicht geschrieben werden.", e);
        }
        finally
        {
            foreach (var q in quellen.Values) q.Dispose();
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static PdfDocument Oeffnen(string pfad)
    {
        var name = Path.GetFileName(pfad);
        try
        {
            return PdfReader.Open(pfad, PdfDocumentOpenMode.Import);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new PdfLeseException(name, PdfFehlerGrund.Defekt, e);
        }
        catch (Exception e)
        {
            var passwort = e.Message.Contains("password", StringComparison.OrdinalIgnoreCase);
            throw new PdfLeseException(name, passwort ? PdfFehlerGrund.PasswortGeschuetzt : PdfFehlerGrund.Defekt, e);
        }
    }

    private void MetadatenSetzen(PdfDocument ziel, IReadOnlyList<Blatt> blaetter, Dictionary<string, PdfDocument> quellen)
    {
        var verwendet = blaetter.Select(b => quellen[b.Quelldatei]).Distinct().Select(d => d.Info).ToList();
        ziel.Info.Title = Gemeinsam(verwendet.Select(i => i.Title));
        ziel.Info.Author = Gemeinsam(verwendet.Select(i => i.Author));
        ziel.Info.Subject = Gemeinsam(verwendet.Select(i => i.Subject));
        ziel.Info.Keywords = Gemeinsam(verwendet.Select(i => i.Keywords));
        ziel.Info.Creator = Gemeinsam(verwendet.Select(i => i.Creator));
        var jetzt = _zeit.GetUtcNow().UtcDateTime;
        ziel.Info.CreationDate = jetzt;
        ziel.Info.ModificationDate = jetzt;
        ziel.Info.Elements.SetString("/Producer", Produzent);
    }

    /// <summary>Gemeinsamer Wert aller Quellen; bei Widerspruch (unterschiedliche Werte) leer.</summary>
    private static string Gemeinsam(IEnumerable<string?> werte)
    {
        var liste = werte.Select(w => w ?? "").Distinct(StringComparer.Ordinal).ToList();
        return liste.Count == 1 ? liste[0] : "";
    }

    private static void FormularUebernehmen(PdfDocument ziel, IReadOnlyList<Blatt> blaetter, Dictionary<string, PdfDocument> quellen)
        => AcroFormUebernahme.Anwenden(ziel, blaetter.Select(b => quellen[b.Quelldatei]).Distinct().ToList());
}
