using Avalonia.Controls;

namespace PdfArranger.App.Views;

/// <summary>Quelle eines Bildschirm-Skalierungsfaktors mit Änderungsereignis.</summary>
public interface ISkalierungsQuelle
{
    double Faktor { get; }
    event EventHandler? Geaendert;
}

/// <summary>Adapter: <see cref="TopLevel.RenderScaling"/> / <see cref="TopLevel.ScalingChanged"/>.</summary>
public sealed class TopLevelSkalierung(TopLevel topLevel) : ISkalierungsQuelle
{
    public double Faktor => topLevel.RenderScaling;

    public event EventHandler? Geaendert
    {
        add => topLevel.ScalingChanged += value;
        remove => topLevel.ScalingChanged -= value;
    }
}

/// <summary>
/// Verbindet eine Skalierungsquelle mit einem Ziel (z. B. HauptansichtViewModel.SkalierungSetzen).
/// Gültige Werte werden bei Anmeldung und bei jeder Änderung weitergereicht, ungültige ignoriert.
/// </summary>
public sealed class SkalierungsAbo(Action<double> ziel) : IDisposable
{
    private ISkalierungsQuelle? _quelle;

    public void Anmelden(ISkalierungsQuelle quelle)
    {
        Abmelden();
        _quelle = quelle;
        quelle.Geaendert += OnGeaendert;
        Weiterreichen();
    }

    public void Abmelden()
    {
        if (_quelle is null)
            return;
        _quelle.Geaendert -= OnGeaendert;
        _quelle = null;
    }

    /// <summary>Reicht den aktuellen Faktor erneut weiter (z. B. nach DataContext-Wechsel).</summary>
    public void Weiterreichen()
    {
        if (_quelle is { Faktor: var f } && double.IsFinite(f) && f > 0)
            ziel(f);
    }

    public void Dispose() => Abmelden();

    private void OnGeaendert(object? sender, EventArgs e) => Weiterreichen();
}
