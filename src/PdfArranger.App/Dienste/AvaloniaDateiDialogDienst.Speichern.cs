using Avalonia.Controls;
using PdfArranger.App.Views;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Dienste;

/// <summary>
/// Speichern-Teil (AP20). Der Dialog fragt bewusst NICHT nach dem Überschreiben;
/// die Rückfrage stellt der Speicherdienst genau einmal (siehe spec/speichern.md).
/// </summary>
public sealed partial class AvaloniaDateiDialogDienst
{
    public async Task<SpeicherAuswahl?> ZielDateiWaehlenAsync(bool entfernenVorbelegt, CancellationToken ct = default)
    {
        if (_fenster.Hauptfenster is not Window besitzer)
            return null;

        var dialog = new SpeichernDialog(entfernenVorbelegt);
        return await dialog.ShowDialog<SpeicherAuswahl?>(besitzer);
    }
}
