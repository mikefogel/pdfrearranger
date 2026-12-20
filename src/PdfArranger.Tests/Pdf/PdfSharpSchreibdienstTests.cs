using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;
using PdfArranger.Pdf;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfArranger.Tests.Pdf;

public sealed class PdfSharpSchreibdienstTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "pdfarr-" + Guid.NewGuid().ToString("N"));
    private readonly FakeZeit _zeit = new(new DateTimeOffset(2026, 5, 4, 10, 30, 0, TimeSpan.Zero));

    public PdfSharpSchreibdienstTests() => Directory.CreateDirectory(_ordner);

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    private string Datei(string name, byte[] inhalt)
    {
        var pfad = Path.Combine(_ordner, name);
        File.WriteAllBytes(pfad, inhalt);
        return pfad;
    }

    private static IReadOnlyDictionary<string, string> Info(string titel, string autor) => new Dictionary<string, string>
    {
        ["Title"] = titel, ["Author"] = autor, ["Subject"] = "Betreff", ["Keywords"] = "a b", ["Creator"] = "Quelle",
        ["Producer"] = "Altprogramm",
    };

    private Task Schreibe(string ziel, params Blatt[] blaetter) =>
        new PdfSharpSchreibdienst(_zeit).SchreibeAsync(ziel, blaetter);

    private static PdfDocument Lese(string pfad) => PdfReader.Open(pfad, PdfDocumentOpenMode.Import);

    [Fact]
    public async Task Schreibt_Blaetter_in_gegebener_Reihenfolge_aus_zwei_Quellen()
    {
        var a = Datei("a.pdf", TestPdfs.Normal((100, 200), (110, 210)));
        var b = Datei("b.pdf", TestPdfs.Normal((300, 400)));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(b, 1), new Blatt(a, 2), new Blatt(a, 1), new Blatt(a, 2));

        using var doc = Lese(ziel);
        Assert.Equal([300, 110, 100, 110], doc.Pages.Cast<PdfPage>().Select(p => (int)p.Width.Point));
        Assert.Single(Directory.GetFiles(_ordner, "aus*"));
        Assert.Empty(Directory.GetFiles(_ordner, ".*.tmp"));
    }

    [Fact]
    public async Task Drehung_wird_zur_Quellrotation_addiert()
    {
        var q = Datei("q.pdf", FormularPdfs.Bauen("f", "v", [90, 0, 270]));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(q, 1, Drehung.AusGrad(90)), new Blatt(q, 2, Drehung.AusGrad(270)),
            new Blatt(q, 3, Drehung.AusGrad(180)), new Blatt(q, 2));

        using var doc = Lese(ziel);
        Assert.Equal([180, 270, 90, 0], doc.Pages.Cast<PdfPage>().Select(p => p.Rotate));
    }

    [Fact]
    public async Task Formularfeld_und_Wert_bleiben_erhalten_Lesezeichen_entfallen()
    {
        var q = Datei("q.pdf", FormularPdfs.Bauen("feld1", "Hallo", [0, 0]));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(q, 1));

        using var doc = Lese(ziel);
        var form = doc.Internals.Catalog.Elements.GetDictionary("/AcroForm");
        Assert.NotNull(form);
        var felder = form.Elements.GetArray("/Fields");
        Assert.NotNull(felder);
        var feld = Assert.IsType<PdfDictionary>(((PdfSharp.Pdf.Advanced.PdfReference)felder.Elements[0]).Value);
        Assert.Equal("feld1", feld.Elements.GetString("/T"));
        Assert.Equal("Hallo", feld.Elements.GetString("/V"));
        Assert.Equal("/Widget", feld.Elements.GetName("/Subtype"));
        Assert.Null(doc.Internals.Catalog.Elements.GetDictionary("/Outlines"));
        Assert.Equal(1, doc.PageCount);
        Assert.Equal(1, await new PdfiumLesedienst().LeseSeitenzahlAsync(ziel));
    }

    [Fact]
    public async Task Seite_ohne_Formularfeld_erzeugt_kein_AcroForm()
    {
        var q = Datei("q.pdf", FormularPdfs.Bauen("feld1", "Hallo", [0, 0]));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(q, 2));

        using var doc = Lese(ziel);
        Assert.Null(doc.Internals.Catalog.Elements.GetDictionary("/AcroForm"));
    }

    [Fact]
    public async Task Gleiche_Metadaten_werden_uebernommen_Datum_und_Produzent_neu()
    {
        var a = Datei("a.pdf", FormularPdfs.Bauen("f1", "v", [0], Info("Titel", "Autor")));
        var b = Datei("b.pdf", FormularPdfs.Bauen("f2", "v", [0], Info("Titel", "Autor")));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(a, 1), new Blatt(b, 1));

        using var doc = Lese(ziel);
        Assert.Equal("Titel", doc.Info.Title);
        Assert.Equal("Autor", doc.Info.Author);
        Assert.Equal("Betreff", doc.Info.Subject);
        Assert.Equal("a b", doc.Info.Keywords);
        Assert.Equal("Quelle", doc.Info.Creator);
        Assert.Equal(PdfSharpSchreibdienst.Produzent, doc.Info.Elements.GetString("/Producer"));
        Assert.Equal(new DateTime(2026, 5, 4, 10, 30, 0, DateTimeKind.Utc), doc.Info.CreationDate.ToUniversalTime(), TimeSpan.FromSeconds(1));
        Assert.Equal(doc.Info.CreationDate, doc.Info.ModificationDate);
    }

    [Fact]
    public async Task Verschiedene_Metadaten_bleiben_leer_nur_gespeicherte_Quellen_zaehlen()
    {
        var a = Datei("a.pdf", FormularPdfs.Bauen("f1", "v", [0], Info("Titel A", "Autor")));
        var b = Datei("b.pdf", FormularPdfs.Bauen("f2", "v", [0], Info("Titel B", "Autor")));
        var c = Datei("c.pdf", FormularPdfs.Bauen("f3", "v", [0], Info("Titel C", "Anderer")));
        var ziel = Path.Combine(_ordner, "aus.pdf");

        await Schreibe(ziel, new Blatt(a, 1), new Blatt(b, 1));

        using var doc = Lese(ziel);
        Assert.Equal("", doc.Info.Title);
        Assert.Equal("Autor", doc.Info.Author);
        Assert.NotEmpty(c);
    }

    [Fact]
    public async Task Quelldateien_bleiben_unveraendert()
    {
        var q = Datei("q.pdf", FormularPdfs.Bauen("f", "v", [0, 0]));
        var vorher = File.ReadAllBytes(q);

        await Schreibe(Path.Combine(_ordner, "aus.pdf"), new Blatt(q, 2), new Blatt(q, 1, Drehung.AusGrad(90)));

        Assert.Equal(vorher, File.ReadAllBytes(q));
    }

    [Fact]
    public async Task Defekte_Quelle_wirft_PdfLeseException_ohne_Zieldatei()
    {
        var q = Datei("kaputt.pdf", TestPdfs.Defekt());
        var ziel = Path.Combine(_ordner, "aus.pdf");

        var e = await Assert.ThrowsAsync<PdfLeseException>(() => Schreibe(ziel, new Blatt(q, 1)));

        Assert.Equal("kaputt.pdf", e.Dateiname);
        Assert.False(File.Exists(ziel));
        Assert.Empty(Directory.GetFiles(_ordner, ".*.tmp"));
    }

    [Fact]
    public async Task Nicht_beschreibbares_Ziel_wirft_PdfSchreibException()
    {
        var q = Datei("q.pdf", TestPdfs.Normal((100, 100)));
        var ziel = Path.Combine(_ordner, "gibtsnicht", "aus.pdf");

        await Assert.ThrowsAsync<PdfSchreibException>(() => Schreibe(ziel, new Blatt(q, 1)));
    }

    [Fact]
    public async Task Fehlende_Seite_wirft_PdfSchreibException()
    {
        var q = Datei("q.pdf", TestPdfs.Normal((100, 100)));
        await Assert.ThrowsAsync<PdfSchreibException>(() => Schreibe(Path.Combine(_ordner, "aus.pdf"), new Blatt(q, 5)));
    }

    [Fact]
    public async Task Vorhandene_Zieldatei_wird_ersetzt()
    {
        var q = Datei("q.pdf", TestPdfs.Normal((100, 100)));
        var ziel = Datei("aus.pdf", [1, 2, 3]);

        await Schreibe(ziel, new Blatt(q, 1));

        using var doc = Lese(ziel);
        Assert.Equal(1, doc.PageCount);
    }

    private sealed class FakeZeit(DateTimeOffset jetzt) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => jetzt;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
