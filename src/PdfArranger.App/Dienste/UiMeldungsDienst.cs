using CommunityToolkit.Mvvm.ComponentModel;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Dienste;

/// <summary>
/// Meldungsdienst für die Statuszeile. Dialoge (Überschreiben-Rückfrage) folgen in AP19/AP20;
/// bis dahin liefert <see cref="UeberschreibenBestaetigenAsync"/> den sicheren Standardwert
/// „nicht überschreiben“ (false), damit nie versehentlich eine Datei überschrieben wird.
/// </summary>
public sealed partial class UiMeldungsDienst : ObservableObject, IMeldungsDienst, IStatuszeile
{
    [ObservableProperty]
    private string _text = string.Empty;

    [ObservableProperty]
    private bool _istFehler;

    public void Informieren(string text) => Setzen(text, false);

    public void FehlerMelden(string text) => Setzen(text, true);

    public Task<bool> UeberschreibenBestaetigenAsync(string zieldatei, CancellationToken ct = default) =>
        Task.FromResult(false);

    private void Setzen(string text, bool fehler)
    {
        IstFehler = fehler;
        Text = text ?? string.Empty;
    }
}
