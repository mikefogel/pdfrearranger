using Avalonia.Controls;

namespace PdfArranger.App.Dienste;

/// <summary>Hält das Hauptfenster; wird beim Start vom Composition Root gesetzt.</summary>
public sealed class FensterProvider : IFensterProvider
{
    public TopLevel? Hauptfenster { get; private set; }

    public void Setzen(TopLevel fenster) => Hauptfenster = fenster ?? throw new ArgumentNullException(nameof(fenster));
}
