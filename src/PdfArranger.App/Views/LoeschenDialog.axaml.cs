using Avalonia.Controls;

namespace PdfArranger.App.Views;

/// <summary>
/// Rückfrage vor dem Löschen mehrerer Blätter; Ergebnis über <c>ShowDialog&lt;bool&gt;</c> (true = löschen).
/// Standard und Esc sind „Abbrechen“ (false).
/// </summary>
public partial class LoeschenDialog : Window
{
    public LoeschenDialog() : this(0)
    {
    }

    public LoeschenDialog(int anzahl)
    {
        InitializeComponent();
        Frage.Text = $"{anzahl} Blätter werden gelöscht. Das lässt sich nicht rückgängig machen. Fortfahren?";
        LoeschenButton.Click += (_, _) => Close(true);
        AbbrechenButton.Click += (_, _) => Close(false);
        Opened += (_, _) => AbbrechenButton.Focus();
    }
}
