namespace PdfArranger.Core.Dienste;

/// <summary>Plattformneutrales Rasterbild (BGRA, 8 Bit je Kanal, zeilenweise, ohne Zeilenversatz).</summary>
public sealed class Bilddaten
{
    public const int BytesProPixel = 4;

    public Bilddaten(int breite, int hoehe, byte[] pixel)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(breite, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(hoehe, 1);
        ArgumentNullException.ThrowIfNull(pixel);
        if (pixel.Length != (long)breite * hoehe * BytesProPixel)
            throw new ArgumentException("Pixelanzahl passt nicht zu Breite und Höhe.", nameof(pixel));
        Breite = breite;
        Hoehe = hoehe;
        Pixel = (byte[])pixel.Clone();
    }

    public int Breite { get; }

    public int Hoehe { get; }

    /// <summary>Kopie der Pixeldaten (BGRA).</summary>
    public byte[] Pixel { get; }
}
