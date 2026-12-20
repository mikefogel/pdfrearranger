using PdfArranger.App.Logik;

namespace PdfArranger.Tests.Logik;

public class EinfuegePositionTests
{
    // Drei Zeilen à 100 dp: 0-100, 100-200, 200-300.
    private static readonly ZeilenLage[] Zeilen = [new(0, 100), new(100, 100), new(200, 100)];

    [Theory]
    [InlineData(-20, 0)]
    [InlineData(10, 0)]
    [InlineData(49, 0)]
    [InlineData(51, 1)]
    [InlineData(149, 1)]
    [InlineData(151, 2)]
    [InlineData(251, 3)]
    [InlineData(900, 3)]
    public void Einfuegeindex_aus_Mausposition(double y, int erwartet) =>
        Assert.Equal(erwartet, EinfuegePosition.Einfuegeindex(Zeilen, y));

    [Fact]
    public void Einfuegeindex_ohne_Zeilen_ist_null() =>
        Assert.Equal(0, EinfuegePosition.Einfuegeindex([], 10));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 100)]
    [InlineData(3, 300)]
    public void MarkeY_liegt_an_Zeilengrenze(int index, double erwartet) =>
        Assert.Equal(erwartet, EinfuegePosition.MarkeY(Zeilen, index));

    [Theory]
    [InlineData(2, 0, 0)] // nach oben, Anfang
    [InlineData(3, 1, 1)] // nach oben
    [InlineData(0, 3, 2)] // nach unten, Ende
    [InlineData(0, 2, 1)] // nach unten
    [InlineData(1, 1, 1)] // Lücke direkt vor sich: keine Änderung
    [InlineData(1, 2, 1)] // Lücke direkt dahinter: keine Änderung
    public void Zielindex(int quelle, int einfuegen, int erwartet) =>
        Assert.Equal(erwartet, EinfuegePosition.Zielindex(quelle, einfuegen));
}
