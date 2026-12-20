using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Views;

/// <summary>
/// Reine View-Logik des Speichern-Dialogs. Schließt mit <see cref="SpeicherAuswahl"/> oder <c>null</c> (Abbruch).
/// Fragt nicht nach dem Überschreiben (<c>ShowOverwritePrompt = false</c>), das tut der Speicherdienst.
/// </summary>
public partial class SpeichernDialog : Window
{
    public SpeichernDialog() : this(true)
    {
    }

    public SpeichernDialog(bool entfernenVorbelegt)
    {
        InitializeComponent();
        EntfernenKasten.IsChecked = entfernenVorbelegt;
        ZielPfad.TextChanged += (_, _) => OkButton.IsEnabled = !string.IsNullOrWhiteSpace(ZielPfad.Text);
        DurchsuchenButton.Click += async (_, _) => await DurchsuchenAsync();
        Opened += (_, _) => ZielPfad.Focus();
        OkButton.Click += (_, _) => Bestaetigen();
        AbbrechenButton.Click += (_, _) => Close(null);
    }

    private async Task DurchsuchenAsync()
    {
        if (!StorageProvider.CanSave)
            return;

        var datei = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Speichern unter",
            DefaultExtension = "pdf",
            ShowOverwritePrompt = false,
            FileTypeChoices = [FilePickerFileTypes.Pdf]
        });

        if (datei?.TryGetLocalPath() is { } pfad)
            ZielPfad.Text = pfad;
    }

    private void Bestaetigen()
    {
        var pfad = SpeicherPfad.MitPdfEndung(ZielPfad.Text);
        if (pfad is null)
            return;

        Close(new SpeicherAuswahl(pfad, EntfernenKasten.IsChecked == true));
    }
}
