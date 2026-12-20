using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Views;

/// <summary>Wandelt plattformneutrale <see cref="Bilddaten"/> (BGRA) in eine Avalonia-Bitmap.</summary>
public sealed class BilddatenZuBitmapConverter : IValueConverter
{
    public static BilddatenZuBitmapConverter Instanz { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not Bilddaten bild)
            return null;
        var bitmap = new WriteableBitmap(
            new PixelSize(bild.Breite, bild.Hoehe), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var puffer = bitmap.Lock();
        var quelle = bild.Pixel;
        var zeilenBytes = bild.Breite * Bilddaten.BytesProPixel;
        for (var y = 0; y < bild.Hoehe; y++)
            System.Runtime.InteropServices.Marshal.Copy(quelle, y * zeilenBytes, puffer.Address + y * puffer.RowBytes, zeilenBytes);
        return bitmap;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
