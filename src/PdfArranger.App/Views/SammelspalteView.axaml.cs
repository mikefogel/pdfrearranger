using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PdfArranger.App.Logik;
using PdfArranger.App.ViewModels;

namespace PdfArranger.App.Views;

/// <summary>Reine View-Logik der Sammelspalte: Zeigerklick, Tastaturfokus und Kontextmenü leiten ans ViewModel weiter.</summary>
public partial class SammelspalteView : UserControl
{
    public SammelspalteView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, ZeileGedrueckt, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(KeyDownEvent, TasteGedrueckt);
    }

    private SammelspalteViewModel? Spalte => DataContext as SammelspalteViewModel;

    private void ZeileGedrueckt(object? sender, PointerPressedEventArgs e)
    {
        if (Spalte is not { } spalte || ZeileVon(e.Source) is not { } zeile)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || IstInSchaltflaeche(e.Source))
            return;

        zeile.Focus();
        spalte.EintragAktivieren(zeile.DataContext as SammelspaltenEintrag, ModusVon(e.KeyModifiers));
    }

    private void TasteGedrueckt(object? sender, KeyEventArgs e)
    {
        if (Spalte is not { } spalte || ZeileVon(e.Source) is not { DataContext: SammelspaltenEintrag eintrag })
            return;
        if (e.Source is Button)
            return;

        if (e.Key is Key.Space or Key.Enter)
        {
            spalte.EintragAktivieren(eintrag, e.KeyModifiers.HasFlag(KeyModifiers.Control) ? KlickModus.Strg : KlickModus.Normal);
            e.Handled = true;
            return;
        }

        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Up or Key.Down))
            return;

        var richtung = e.Key == Key.Up ? RasterRichtung.Hoch : RasterRichtung.Runter;
        var index = spalte.Eintraege.IndexOf(eintrag);
        if (RasterNavigation.Ziel(index, spalte.Eintraege.Count, 1, richtung) is { } ziel
            && Liste.ContainerFromIndex(ziel) is { } container
            && container.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("zeile")) is { } rahmen)
        {
            rahmen.BringIntoView();
            rahmen.Focus(NavigationMethod.Directional);
        }
        e.Handled = true;
    }

    private static Border? ZeileVon(object? quelle) =>
        (quelle as Visual)?.GetSelfAndVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("zeile"));

    private static bool IstInSchaltflaeche(object? quelle) =>
        (quelle as Visual)?.GetSelfAndVisualAncestors().OfType<Button>().Any() == true;

    private static KlickModus ModusVon(KeyModifiers modifier) =>
        modifier.HasFlag(KeyModifiers.Shift) ? KlickModus.Shift
        : modifier.HasFlag(KeyModifiers.Control) ? KlickModus.Strg
        : KlickModus.Normal;

    private static SammelspaltenEintrag? EintragVonMenue(object? sender) =>
        (sender as Control)?.DataContext as SammelspaltenEintrag;

    private void OnKontextNachLinks(object? sender, RoutedEventArgs e) => EintragVonMenue(sender)?.NachLinksDrehenCommand.Execute(null);

    private void OnKontextNachRechts(object? sender, RoutedEventArgs e) => EintragVonMenue(sender)?.NachRechtsDrehenCommand.Execute(null);

    private void OnKontextEntfernen(object? sender, RoutedEventArgs e) => EintragVonMenue(sender)?.EntfernenCommand.Execute(null);
}
