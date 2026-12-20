using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PdfArranger.App.ViewModels;

namespace PdfArranger.App.Views;

public partial class HauptansichtView : UserControl
{
    public HauptansichtView()
    {
        InitializeComponent();
        AddHandler(PointerWheelChangedEvent, ZoomPerMausrad, RoutingStrategies.Tunnel);
    }

    /// <summary>Strg+Mausrad ändert den Zoom statt zu scrollen (reine View-Logik).</summary>
    private void ZoomPerMausrad(object? sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || DataContext is not HauptansichtViewModel vm)
            return;
        if (e.Delta.Y > 0) vm.ZoomVergroessernCommand.Execute(null);
        else if (e.Delta.Y < 0) vm.ZoomVerkleinernCommand.Execute(null);
        e.Handled = true;
    }
}
