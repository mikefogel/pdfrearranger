namespace PdfArranger.Core.Modell;

/// <summary>Drehung eines Blatts in 90°-Schritten; immer normalisiert auf 0, 90, 180 oder 270 Grad.</summary>
public readonly record struct Drehung
{
    private readonly int _grad;

    private Drehung(int grad) => _grad = grad;

    public int Grad => _grad;

    public static Drehung Keine => default;

    /// <summary>Erzeugt eine Drehung aus einem Vielfachen von 90 (auch negativ oder über 360).</summary>
    public static Drehung AusGrad(int grad)
    {
        if (grad % 90 != 0)
            throw new ArgumentOutOfRangeException(nameof(grad), grad, "Drehung muss ein Vielfaches von 90 Grad sein.");
        return new Drehung(((grad % 360) + 360) % 360);
    }

    public Drehung NachLinks() => AusGrad(_grad - 90);

    public Drehung NachRechts() => AusGrad(_grad + 90);

    /// <summary>Addiert eine weitere Drehung (z. B. zur bereits in der Quelle gesetzten Seitendrehung).</summary>
    public Drehung Addiere(Drehung weitere) => AusGrad(_grad + weitere._grad);

    public override string ToString() => $"{_grad}°";
}
