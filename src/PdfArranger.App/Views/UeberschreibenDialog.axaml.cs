using Avalonia.Controls;

namespace PdfArranger.App.Views;

/// <summary>Ja/Nein-Rückfrage vor dem Überschreiben; Ergebnis über <c>ShowDialog&lt;bool&gt;</c>. Standard ist „Nein“.</summary>
public partial class UeberschreibenDialog : Window
{
    public UeberschreibenDialog() : this(string.Empty)
    {
    }

    public UeberschreibenDialog(string zieldatei)
    {
        InitializeComponent();
        Frage.Text = $"Die Datei „{zieldatei}“ ist bereits vorhanden. Soll sie überschrieben werden?";
        JaButton.Click += (_, _) => Close(true);
        NeinButton.Click += (_, _) => Close(false);
    }
}
