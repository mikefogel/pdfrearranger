using Avalonia.Controls;

namespace PdfArranger.App.Dienste;

/// <summary>Liefert das Hauptfenster (TopLevel) für Dienste, die Plattformdialoge öffnen.</summary>
public interface IFensterProvider
{
    /// <summary>Das Hauptfenster; <c>null</c>, solange keines gesetzt ist.</summary>
    TopLevel? Hauptfenster { get; }
}
