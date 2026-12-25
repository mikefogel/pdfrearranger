using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Leer;

/// <summary>
/// Regressionstests der Schwellenkalibrierung (AP9a). Alle Bilder entstehen prozedural mit festem Zufallssaat in
/// der Renderbreite 800 (A4: 800 x 1131, rund 3,8 Pixel je Millimeter); es gibt keine Fremdinhalte.
/// </summary>
public sealed class KalibrierungTests
{
    private const int B = 800, H = 1131;
    private const double PixelProMm = B / 210.0;
    private readonly BildPruefer _pruefer = new();

    private static float[] Papier(float wert) => Enumerable.Repeat(wert, B * H).ToArray();

    private static void Tinte(float[] bild, int x, int y, float kontrast)
    {
        if (x < 0 || y < 0 || x >= B || y >= H) return;
        ref var p = ref bild[y * B + x];
        p = Math.Min(p, p - kontrast);
    }

    private static void Rechteck(float[] bild, int x0, int y0, int breite, int hoehe, float kontrast)
    {
        for (var y = y0; y < y0 + hoehe; y++)
            for (var x = x0; x < x0 + breite; x++)
                Tinte(bild, x, y, kontrast);
    }

    private static void Linie(float[] bild, double x0, double y0, double x1, double y1, int dicke, float kontrast)
    {
        var n = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
        for (var i = 0; i <= n; i++)
        {
            var t = (double)i / n;
            Rechteck(bild, (int)(x0 + (x1 - x0) * t), (int)(y0 + (y1 - y0) * t), dicke, dicke, kontrast);
        }
    }

    private static void Rauschen(float[] bild, double sigma, int seed)
    {
        var r = new Random(seed);
        for (var i = 0; i < bild.Length; i++)
            bild[i] += (float)(sigma * Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()));
    }

    private static void Papiertextur(float[] bild, double amplitude, int seed)
    {
        const int Gitter = 16;
        var r = new Random(seed);
        var knoten = new double[(Gitter + 1) * (Gitter + 1)];
        for (var i = 0; i < knoten.Length; i++) knoten[i] = (r.NextDouble() * 2 - 1) * amplitude;
        for (var y = 0; y < H; y++)
            for (var x = 0; x < B; x++)
            {
                double gx = x * (double)Gitter / B, gy = y * (double)Gitter / H;
                int x0 = (int)gx, y0 = (int)gy;
                double fx = gx - x0, fy = gy - y0;
                var oben = knoten[y0 * (Gitter + 1) + x0] * (1 - fx) + knoten[y0 * (Gitter + 1) + x0 + 1] * fx;
                var unten = knoten[(y0 + 1) * (Gitter + 1) + x0] * (1 - fx) + knoten[(y0 + 1) * (Gitter + 1) + x0 + 1] * fx;
                bild[y * B + x] += (float)(oben * (1 - fy) + unten * fy);
            }
    }

    private static Bilddaten Bild(float[] grau)
    {
        var px = new byte[B * H * 4];
        for (var i = 0; i < grau.Length; i++)
        {
            px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = (byte)Math.Clamp(grau[i] + 0.5f, 0, 255);
            px[i * 4 + 3] = 255;
        }
        return new Bilddaten(B, H, px);
    }

    private bool IstLeer(float[] grau) => _pruefer.IstLeer(Bild(grau));

    [Fact]
    public void Standardwerte_entsprechen_der_Kalibrierung()
    {
        var o = BlattPruefOptionen.Standard;
        Assert.Equal(24, o.Kontrast);
        Assert.Equal(8, o.MinFleckPixel);
        Assert.Equal(0.03, o.Randanteil);
        Assert.Equal(800, o.RenderBreite);
    }

    // ---- muss leer bleiben: übliche Scan-Störungen ----

    [Fact]
    public void Papiertextur_mit_Korn_und_Schleier_ist_leer()
    {
        var bild = Papier(225);
        Papiertextur(bild, 6, 1);
        Rauschen(bild, 3, 2);
        Assert.True(IstLeer(bild));
    }

    [Theory]
    [InlineData(4.0, 11)]
    [InlineData(8.0, 12)]
    [InlineData(12.0, 13)]
    public void Gauss_Rauschen_ist_leer(double sigma, int seed)
    {
        var bild = Papier(245);
        Rauschen(bild, sigma, seed);
        Assert.True(IstLeer(bild));
    }

    [Fact]
    public void Salz_und_Pfeffer_mit_einem_Prozent_ist_leer()
    {
        var bild = Papier(250);
        var r = new Random(21);
        for (var i = 0; i < B * H / 100; i++) bild[r.Next(bild.Length)] = r.Next(2) * 255;
        Assert.True(IstLeer(bild));
    }

    [Fact]
    public void Starker_Grauschleier_mit_Rauschen_ist_leer()
    {
        var bild = Papier(130);
        Papiertextur(bild, 4, 3);
        Rauschen(bild, 6, 4);
        Assert.True(IstLeer(bild));
    }

    [Fact]
    public void Feiner_Staub_ist_leer()
    {
        var bild = Papier(245);
        var r = new Random(31);
        for (var i = 0; i < 60; i++) Rechteck(bild, r.Next(60, B - 60), r.Next(80, H - 80), 2, 2, 110);
        Rauschen(bild, 3, 32);
        Assert.True(IstLeer(bild));
    }

    [Fact]
    public void Schmale_Randschatten_sind_leer()
    {
        var bild = Papier(245);
        var breite = (int)(4 * PixelProMm);
        for (var y = 0; y < H; y++)
            for (var x = 0; x < breite; x++)
            {
                var tiefe = 150f * (1 - x / (float)breite);
                bild[y * B + x] -= tiefe;
                bild[y * B + (B - 1 - x)] -= tiefe;
            }
        Rauschen(bild, 4, 41);
        Assert.True(IstLeer(bild));
    }

    // ---- darf nie entfernt werden: schwacher echter Inhalt ----

    [Fact]
    public void Seitenzahl_zwoelf_Millimeter_ueber_dem_Unterrand_ist_Inhalt()
    {
        var bild = Papier(245);
        var y0 = H - (int)(12 * PixelProMm) - 16;
        Rechteck(bild, 395, y0, 2, 16, 110); // „H“: zwei Stege und Querbalken
        Rechteck(bild, 405, y0, 2, 16, 110);
        Rechteck(bild, 395, y0 + 7, 12, 2, 110);
        Rauschen(bild, 3, 51);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Seitenzahl_in_der_Kopfzeile_ist_Inhalt()
    {
        var bild = Papier(245);
        var y0 = (int)(12 * PixelProMm);
        Rechteck(bild, 600, y0, 2, 16, 110);
        Rechteck(bild, 610, y0, 2, 16, 110);
        Rechteck(bild, 600, y0 + 7, 12, 2, 110);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Haarduenne_blasse_Linie_ist_Inhalt()
    {
        var bild = Papier(245);
        Rechteck(bild, 200, 500, 300, 1, 45);
        Rauschen(bild, 3, 61);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Blasse_Bleistiftschrift_ist_Inhalt()
    {
        var bild = Papier(245);
        double x = 250, y = 600;
        var r = new Random(71);
        for (var i = 0; i < 7; i++)
        {
            double nx = x + 20 + r.Next(25), ny = 600 + r.Next(-18, 19);
            Linie(bild, x, y, nx, ny, 2, 60);
            x = nx; y = ny;
        }
        Papiertextur(bild, 3, 72);
        Rauschen(bild, 3, 73);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Heller_Stempelring_ist_Inhalt()
    {
        var bild = Papier(245);
        const double cx = 400, cy = 500, radius = 60;
        for (var y = 0; y < H; y++)
            for (var x = 0; x < B; x++)
                if (Math.Abs(Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius) < 1.8)
                    bild[y * B + x] -= 50;
        Rauschen(bild, 4, 81);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Einzelne_blasse_Textzeile_ist_Inhalt()
    {
        var bild = Papier(240);
        for (var wort = 0; wort < 9; wort++)
            Rechteck(bild, 120 + wort * 55, 700, 42, 3, 70);
        Rauschen(bild, 4, 91);
        Assert.False(IstLeer(bild));
    }

    [Fact]
    public void Kleines_Logo_mit_zwei_Millimetern_ist_Inhalt()
    {
        var bild = Papier(245);
        Rechteck(bild, 300, 300, 8, 8, 80);
        Assert.False(IstLeer(bild));
    }
}
