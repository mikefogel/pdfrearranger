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
        AddHandler(DragDrop.DragEnterEvent, OnDragEnter);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private HauptansichtViewModel? Hauptansicht => (DataContext as MainWindowViewModel)?.Hauptansicht;

    // Reine View-Logik: Drop-Feedback (gestrichelter Rahmen) beim Ziehen von Dateien über das Fenster.
    private void OnDragEnter(object? sender, DragEventArgs e) => DropAktivSetzen(e, true);

    private void OnDragOver(object? sender, DragEventArgs e) => DropAktivSetzen(e, true);

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        if (Hauptansicht is { } ansicht)
            ansicht.IstDropAktiv = false;
    }

    private void DropAktivSetzen(DragEventArgs e, bool aktiv)
    {
        var dateien = e.Data.Contains(DataFormats.Files);
        e.DragEffects = dateien ? DragDropEffects.Copy : DragDropEffects.None;
        if (Hauptansicht is { } ansicht)
            ansicht.IstDropAktiv = aktiv && dateien;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (Hauptansicht is { } ansicht)
            ansicht.IstDropAktiv = false;

        if (DataContext is not MainWindowViewModel vm)
            return;
        var pfade = DropPfade.Lokale(
            (e.Data.GetFiles() ?? []).Select(item => item.TryGetLocalPath()));
        if (pfade.Count > 0)
            await vm.LadePfadeAsync(pfade);
    }
}
