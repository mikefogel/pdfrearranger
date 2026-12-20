using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using PdfArranger.App.Dienste;
using PdfArranger.App.ViewModels;

namespace PdfArranger.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;
        var pfade = DropPfade.Lokale(
            (e.Data.GetFiles() ?? []).Select(item => item.TryGetLocalPath()));
        if (pfade.Count > 0)
            await vm.LadePfadeAsync(pfade);
    }
}
