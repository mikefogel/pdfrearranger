using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PdfArranger.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    public string Titel => "PDF-Arranger";

    // Platzhalter: Die Funktionen folgen in AP14, AP19 und AP20.
    [RelayCommand]
    private void PdfLaden()
    {
    }

    [RelayCommand(CanExecute = nameof(KannMarkierteBlaetterSpeichern))]
    private void MarkierteBlaetterSpeichern()
    {
    }

    public bool KannMarkierteBlaetterSpeichern() => false;
}
