namespace PdfArranger.Core.Dienste;

/// <summary>
/// Beurteilt ein gerendertes Bild: Der Hintergrund ist die mittlere (Median-)Helligkeit; Pixel mit ausreichender
/// Abweichung sind Tinte. Der Randstreifen (Scanrand) wird ignoriert; nur zusammenhängende Tintenbereiche ab
/// Mindestgröße gelten als Inhalt. Dadurch sind Weiß, Rauschen, Grauschleier und dunkle Ränder leer,
/// Text, dünne Linien und kleine Logos nicht. Die Größen beziehen sich auf die Renderbreite der Optionen.
/// </summary>
public sealed class BildPruefer(BlattPruefOptionen? optionen = null)
{
    private readonly BlattPruefOptionen _optionen = optionen ?? BlattPruefOptionen.Standard;

    public bool IstLeer(Bilddaten bild)
    {
        ArgumentNullException.ThrowIfNull(bild);
        var b = bild.Breite;
        var h = bild.Hoehe;
        var hell = Helligkeit(bild);
        var hintergrund = Median(hell);

        var randX = (int)Math.Ceiling(b * _optionen.Randanteil);
        var randY = (int)Math.Ceiling(h * _optionen.Randanteil);
        var tinte = new bool[hell.Length];
        for (var y = randY; y < h - randY; y++)
            for (var x = randX; x < b - randX; x++)
                tinte[y * b + x] = Math.Abs(hell[y * b + x] - hintergrund) >= _optionen.Kontrast;

        var besucht = new bool[hell.Length];
        var stapel = new Stack<int>();
        for (var start = 0; start < tinte.Length; start++)
        {
            if (!tinte[start] || besucht[start]) continue;
            if (Fleckgroesse(start, b, h, tinte, besucht, stapel) >= _optionen.MinFleckPixel) return false;
        }
        return true;
    }

    private static int Fleckgroesse(int start, int b, int h, bool[] tinte, bool[] besucht, Stack<int> stapel)
    {
        var groesse = 0;
        besucht[start] = true;
        stapel.Push(start);
        while (stapel.Count > 0)
        {
            var p = stapel.Pop();
            int x = p % b, y = p / b;
            groesse++;
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= b || ny >= h) continue;
                var n = ny * b + nx;
                if (!tinte[n] || besucht[n]) continue;
                besucht[n] = true;
                stapel.Push(n);
            }
        }
        return groesse;
    }

    private static byte[] Helligkeit(Bilddaten bild)
    {
        var px = bild.Pixel;
        var hell = new byte[bild.Breite * bild.Hoehe];
        for (var i = 0; i < hell.Length; i++)
        {
            var o = i * Bilddaten.BytesProPixel; // BGRA
            hell[i] = (byte)((px[o] * 29 + px[o + 1] * 150 + px[o + 2] * 77) >> 8);
        }
        return hell;
    }

    private static int Median(byte[] werte)
    {
        var histogramm = new int[256];
        foreach (var w in werte) histogramm[w]++;
        var summe = 0;
        for (var i = 0; i < 256; i++)
        {
            summe += histogramm[i];
            if (summe * 2 >= werte.Length) return i;
        }
        return 255;
    }
}
