using PdfArranger.App.Dienste;

namespace PdfArranger.Tests.App;

public class StartArgumenteTests
{
    private static readonly string Wurzel = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "arbeit"));

    [Fact]
    public void Relativer_Pfad_wird_zum_Arbeitsverzeichnis_aufgeloest()
    {
        var pfade = StartArgumente.Pfade(["a.pdf", Path.Combine("sub", "b.pdf")], Wurzel);
        Assert.Equal([Path.Combine(Wurzel, "a.pdf"), Path.Combine(Wurzel, "sub", "b.pdf")], pfade);
    }

    [Fact]
    public void Absoluter_Pfad_bleibt_erhalten()
    {
        var absolut = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "x", "c.pdf"));
        Assert.Equal([absolut], StartArgumente.Pfade([absolut], Wurzel));
    }

    [Fact]
    public void FileUri_wird_in_lokalen_Pfad_gewandelt()
    {
        var absolut = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "mit leer", "d.pdf"));
        var uri = new Uri(absolut).AbsoluteUri;
        Assert.Equal([absolut], StartArgumente.Pfade([uri], Wurzel));
    }

    [Fact]
    public void Leer_und_Optionen_werden_ignoriert()
    {
        var pfade = StartArgumente.Pfade(["", "  ", null, "--debug", "-x", "e.pdf"], Wurzel);
        Assert.Equal([Path.Combine(Wurzel, "e.pdf")], pfade);
    }

    [Fact]
    public void Keine_Argumente_ergeben_leere_Liste()
        => Assert.Empty(StartArgumente.Pfade([], Wurzel));

    [Fact]
    public void Duplikate_und_Nicht_PDF_bleiben_fuer_den_Ladedienst_erhalten()
    {
        var pfade = StartArgumente.Pfade(["a.pdf", "a.pdf", "notiz.txt"], Wurzel);
        Assert.Equal(3, pfade.Count);
        Assert.EndsWith("notiz.txt", pfade[2]);
    }
}
