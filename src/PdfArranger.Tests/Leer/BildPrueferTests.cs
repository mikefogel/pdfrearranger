using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Leer;

public sealed class BildPrueferTests
{
    private const int B = 400, H = 560;
    private readonly BildPruefer _pruefer = new();

    private static byte[] Grau(byte wert)
    {
        var px = new byte[B * H * 4];
        for (var i = 0; i < B * H; i++)
        {
            px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = wert;
            px[i * 4 + 3] = 255;
        }
        return px;
    }

    private static void Setze(byte[] px, int x, int y, byte wert)
    {
        var o = (y * B + x) * 4;
        px[o] = px[o + 1] = px[o + 2] = wert;
    }

    private static void Rechteck(byte[] px, int x0, int y0, int breite, int hoehe, byte wert)
    {
        for (var y = y0; y < y0 + hoehe; y++)
            for (var x = x0; x < x0 + breite; x++)
                Setze(px, x, y, wert);
    }

    private static void Rauschen(byte[] px, double sigma, int seed)
    {
        var r = new Random(seed);
        for (var i = 0; i < B * H; i++)
        {
            var g = Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble());
            var v = (byte)Math.Clamp(px[i * 4] + g * sigma, 0, 255);
            px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = v;
        }
    }

    private static Bilddaten Bild(byte[] px) => new(B, H, px);

    [Fact]
    public void Weisse_Flaeche_ist_leer() => Assert.True(_pruefer.IstLeer(Bild(Grau(255))));

    [Theory]
    [InlineData(5.0)]
    [InlineData(12.0)]
    [InlineData(20.0)]
    public void Rauschen_ist_leer(double sigma)
    {
        var px = Grau(250);
        Rauschen(px, sigma, 42);
        Assert.True(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Einzelne_Salz_und_Pfeffer_Punkte_sind_leer()
    {
        var px = Grau(255);
        var r = new Random(7);
        for (var i = 0; i < B * H / 80; i++) Setze(px, r.Next(B), r.Next(H), 0);
        Assert.True(_pruefer.IstLeer(Bild(px)));
    }

    [Theory]
    [InlineData(235)]
    [InlineData(200)]
    [InlineData(150)]
    public void Gleichmaessiger_Grauschleier_ist_leer(byte grau) => Assert.True(_pruefer.IstLeer(Bild(Grau(grau))));

    [Fact]
    public void Grauschleier_mit_Rauschen_ist_leer()
    {
        var px = Grau(215);
        Rauschen(px, 10, 3);
        Assert.True(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Dunkle_Scanraender_ohne_Inhalt_sind_leer()
    {
        var px = Grau(250);
        Rechteck(px, 0, 0, 12, H, 20);
        Rechteck(px, B - 10, 0, 10, H, 30);
        Rechteck(px, 0, 0, B, 8, 25);
        Rechteck(px, 0, H - 14, B, 14, 25);
        Assert.True(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Textaehnliche_Struktur_ist_Inhalt()
    {
        var px = Grau(255);
        for (var zeile = 0; zeile < 6; zeile++)
            for (var wort = 0; wort < 8; wort++)
                Rechteck(px, 60 + wort * 38, 120 + zeile * 20, 28, 3, 40);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Text_auf_verrauschtem_Grauschleier_ist_Inhalt()
    {
        var px = Grau(225);
        Rauschen(px, 8, 11);
        for (var wort = 0; wort < 5; wort++)
            Rechteck(px, 60 + wort * 38, 200, 28, 4, 30);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Duenne_Linie_ist_Inhalt()
    {
        var px = Grau(255);
        Rechteck(px, 100, 280, 150, 1, 0);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Duenne_Linie_auf_Rauschen_ist_Inhalt()
    {
        var px = Grau(250);
        Rauschen(px, 10, 5);
        Rechteck(px, 100, 280, 150, 1, 20);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Kleines_Logo_ist_Inhalt()
    {
        var px = Grau(255);
        Rechteck(px, 200, 300, 6, 6, 60);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Inhalt_neben_dunklem_Scanrand_ist_Inhalt()
    {
        var px = Grau(250);
        Rechteck(px, 0, 0, 12, H, 20);
        Rechteck(px, 200, 300, 20, 3, 0);
        Assert.False(_pruefer.IstLeer(Bild(px)));
    }

    [Fact]
    public void Strengere_Optionen_aendern_das_Ergebnis()
    {
        var px = Grau(255);
        Rechteck(px, 200, 300, 3, 3, 0); // 9 Pixel
        Assert.True(_pruefer.IstLeer(Bild(px)));
        Assert.False(new BildPruefer(new BlattPruefOptionen(minFleckPixel: 4)).IstLeer(Bild(px)));
    }

    [Fact]
    public void Ungueltige_Optionen_werden_abgelehnt()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlattPruefOptionen(kontrast: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlattPruefOptionen(randanteil: 0.8));
    }
}
