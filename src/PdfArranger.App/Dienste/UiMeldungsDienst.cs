using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using PdfArranger.App.Views;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Dienste;

/// <summary>
/// Meldungsdienst für die Statuszeile. Die Überschreib-Rückfrage ist ein Ja/Nein-Dialog am Hauptfenster;
/// ohne Hauptfenster (z. B. in Tests) gilt der sichere Standardwert „nicht überschreiben“ (false).
/// </summary>
public sealed partial class UiMeldungsDienst(IFensterProvider? fenster = null) : ObservableObject, IMeldungsDienst, IStatuszeile
{
    [ObservableProperty]
    private string _text = string.Empty;

    [ObservableProperty]
    private bool _istFehler;

    public void Informieren(string text) => Setzen(text, false);

    public void FehlerMelden(string text) => Setzen(text, true);

    public async Task<bool> UeberschreibenBestaetigenAsync(string zieldatei, CancellationToken ct = default)
    {
        if (fenster?.Hauptfenster is not Window besitzer)
            return false;

        return await new UeberschreibenDialog(zieldatei).ShowDialog<bool>(besitzer);
    }

    public async Task<bool> LoeschenBestaetigenAsync(int anzahl, CancellationToken ct = default)
    {
        if (fenster?.Hauptfenster is not Window besitzer)
            return false;

        return await new LoeschenDialog(anzahl).ShowDialog<bool>(besitzer);
    }

    private void Setzen(string text, bool fehler)
    {
        IstFehler = fehler;
        Text = text ?? string.Empty;
    }
}
