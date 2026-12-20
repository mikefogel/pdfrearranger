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

    private SammelspalteViewModel? _beobachteteSpalte;

    private ColumnDefinition SammelspalteSpalte => Spalten.ColumnDefinitions[2];

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_beobachteteSpalte is { } alt)
            alt.PropertyChanged -= OnSpalteGeaendert;
        _beobachteteSpalte = (DataContext as MainWindowViewModel)?.Sammelspalte;
        if (_beobachteteSpalte is { } neu)
        {
            neu.PropertyChanged += OnSpalteGeaendert;
            SammelspalteSpalte.Width = new GridLength(neu.Breite);
        }
    }

    // Reine View-Logik: gemerkte Breite auf die Spalte anwenden, Trenner-Ergebnis zurückmelden.
    private void OnSpalteGeaendert(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SammelspalteViewModel.Breite) && sender is SammelspalteViewModel spalte
            && Math.Abs(SammelspalteSpalte.ActualWidth - spalte.Breite) > 0.5)
            SammelspalteSpalte.Width = new GridLength(spalte.Breite);
    }

    private void OnTrennerFertig(object? sender, Avalonia.Input.VectorEventArgs e)
    {
        if (_beobachteteSpalte is { } spalte)
            _ = spalte.BreiteMerkenAsync(SammelspalteSpalte.ActualWidth);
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
        if (e.Data.Contains(SammelspalteView.ZiehFormat))
        {
            // Spalten-interner Drag: weder Datei-Drop noch Drop-Feedback.
            if (Hauptansicht is { } intern)
                intern.IstDropAktiv = false;
            return;
        }

        var dateien = e.Data.Contains(DataFormats.Files);
        e.DragEffects = dateien ? DragDropEffects.Copy : DragDropEffects.None;
        if (Hauptansicht is { } ansicht)
            ansicht.IstDropAktiv = aktiv && dateien;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (Hauptansicht is { } ansicht)
            ansicht.IstDropAktiv = false;

        if (DataContext is not MainWindowViewModel vm || e.Data.Contains(SammelspalteView.ZiehFormat))
            return;
        var pfade = DropPfade.Lokale(
            (e.Data.GetFiles() ?? []).Select(item => item.TryGetLocalPath()));
        if (pfade.Count > 0)
            await vm.LadePfadeAsync(pfade);
    }
}
