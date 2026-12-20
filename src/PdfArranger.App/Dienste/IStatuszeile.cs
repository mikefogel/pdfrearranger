using System.ComponentModel;

namespace PdfArranger.App.Dienste;

/// <summary>Anzeigezustand der Statuszeile (Info oder Fehler); das ViewModel beobachtet ihn.</summary>
public interface IStatuszeile : INotifyPropertyChanged
{
    string Text { get; }

    bool IstFehler { get; }
}
