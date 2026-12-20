using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace PdfArranger.App.Views;

/// <summary>
/// Rückfrage vor dem Überschreiben; Ergebnis über <c>ShowDialog&lt;bool&gt;</c> (true = überschreiben).
/// Standard und Esc sind „Abbrechen“ (false).
/// </summary>
public partial class UeberschreibenDialog : Window
{
    public UeberschreibenDialog() : this(string.Empty)
    {
    }

    public UeberschreibenDialog(string zieldatei)
    {
        InitializeComponent();
        Frage.Inlines?.Add(new Run("Die Datei "));
        Frage.Inlines?.Add(new Run($"„{zieldatei}“") { FontWeight = FontWeight.Bold });
        Frage.Inlines?.Add(new Run(" ist bereits vorhanden. Soll sie überschrieben werden?"));
        UeberschreibenButton.Click += (_, _) => Close(true);
        AbbrechenButton.Click += (_, _) => Close(false);
        Opened += (_, _) => AbbrechenButton.Focus();
    }
}
