namespace PdfArranger.Core.Modell;

/// <summary>Eindeutige Kennung eines Blatts; dieselbe Quellseite kann mehrfach geladen werden.</summary>
public readonly record struct BlattId(Guid Wert)
{
    public static BlattId Neu() => new(Guid.NewGuid());

    public override string ToString() => Wert.ToString("N");
}
