using Avalonia.Platform.Storage;
using PdfArranger.Core.Dienste;

namespace PdfArranger.App.Dienste;

/// <summary>
/// Plattformunabhängige Dateidialoge über Avalonia StorageProvider.
/// Der Speichern-Teil (AP20) liegt in <c>AvaloniaDateiDialogDienst.Speichern.cs</c>.
/// </summary>
public sealed partial class AvaloniaDateiDialogDienst(IFensterProvider fenster) : IDateiDialogDienst
{
    private readonly IFensterProvider _fenster = fenster ?? throw new ArgumentNullException(nameof(fenster));

    public async Task<IReadOnlyList<string>> PdfDateienWaehlenAsync(CancellationToken ct = default)
    {
        var storage = _fenster.Hauptfenster?.StorageProvider;
        if (storage is null || !storage.CanOpen)
            return [];

        var dateien = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "PDF laden",
            AllowMultiple = true,
            FileTypeFilter = [PdfDateityp]
        });

        return dateien
            .Select(d => d.TryGetLocalPath())
            .OfType<string>()
            .ToList();
    }

    private static readonly FilePickerFileType PdfDateityp = new("PDF-Dateien")
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
        AppleUniformTypeIdentifiers = ["com.adobe.pdf"]
    };
}
