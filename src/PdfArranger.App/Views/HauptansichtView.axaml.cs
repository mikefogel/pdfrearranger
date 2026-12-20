using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PdfArranger.App.Logik;
using PdfArranger.App.ViewModels;

namespace PdfArranger.App.Views;

public partial class HauptansichtView : UserControl
{
    public HauptansichtView()
    {
        InitializeComponent();
        AddHandler(PointerWheelChangedEvent, ZoomPerMausrad, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, KachelGedrueckt, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(KeyDownEvent, TasteGedrueckt);
        AddHandler(GotFocusEvent, FokusErhalten);
        _skalierung = new SkalierungsAbo(faktor => Ansicht?.SkalierungSetzen(faktor));
        DataContextChanged += (_, _) => _skalierung.Weiterreichen();
    }

    private readonly SkalierungsAbo _skalierung;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } topLevel)
            _skalierung.Anmelden(new TopLevelSkalierung(topLevel));
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _skalierung.Abmelden();
        base.OnDetachedFromVisualTree(e);
    }

    private HauptansichtViewModel? Ansicht => DataContext as HauptansichtViewModel;

    /// <summary>Strg+Mausrad ändert den Zoom statt zu scrollen (reine View-Logik).</summary>
    private void ZoomPerMausrad(object? sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || DataContext is not HauptansichtViewModel vm)
            return;
        if (e.Delta.Y > 0) vm.ZoomVergroessernCommand.Execute(null);
        else if (e.Delta.Y < 0) vm.ZoomVerkleinernCommand.Execute(null);
        e.Handled = true;
    }

    private void KachelGedrueckt(object? sender, PointerPressedEventArgs e)
    {
        if (Ansicht is not { } ansicht || KachelVon(e.Source) is not { } rahmen)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        rahmen.Focus();
        ansicht.KachelAktivieren(rahmen.DataContext as KachelViewModel, ModusVon(e.KeyModifiers));
    }

    private void FokusErhalten(object? sender, GotFocusEventArgs e)
    {
        if (Ansicht is { } ansicht && KachelVon(e.Source) is { DataContext: KachelViewModel kachel })
            ansicht.FokusId = kachel.Id;
    }

    private void TasteGedrueckt(object? sender, KeyEventArgs e)
    {
        if (Ansicht is not { } ansicht)
            return;

        if (e.Key is Key.Space or Key.Enter)
        {
            var aktuell = (KachelVon(e.Source)?.DataContext as KachelViewModel) ?? KachelMitId(ansicht);
            ansicht.KachelAktivieren(aktuell, e.KeyModifiers.HasFlag(KeyModifiers.Control) ? KlickModus.Strg : KlickModus.Normal);
            e.Handled = true;
            return;
        }

        if (RichtungVon(e.Key) is not { } richtung || e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;

        var aktuellId = (KachelVon(e.Source)?.DataContext as KachelViewModel)?.Id ?? ansicht.FokusId;
        if (ansicht.FokusZiel(aktuellId, SpaltenAnzahl(), richtung) is { } ziel)
        {
            FokusSetzen(ziel);
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                ansicht.KachelAktivieren(ziel, KlickModus.Shift);
        }
        e.Handled = true;
    }

    private static KachelViewModel? KachelMitId(HauptansichtViewModel ansicht) =>
        ansicht.FokusId is { } id ? ansicht.Kacheln.FirstOrDefault(k => k.Id == id) : null;

    private void FokusSetzen(KachelViewModel kachel)
    {
        var index = Ansicht!.Kacheln.IndexOf(kachel);
        if (Raster.ContainerFromIndex(index) is not { } container)
            return;
        var rahmen = container.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("fokus"));
        rahmen?.BringIntoView();
        rahmen?.Focus(NavigationMethod.Directional);
    }

    /// <summary>Anzahl der Kacheln in der ersten Zeile des Umbruch-Rasters (für Auf/Ab).</summary>
    private int SpaltenAnzahl()
    {
        var anzahl = Ansicht?.Kacheln.Count ?? 0;
        if (anzahl == 0 || Raster.ContainerFromIndex(0) is not { } erster)
            return 1;
        var zeile = erster.Bounds.Y;
        var spalten = 1;
        while (spalten < anzahl && Raster.ContainerFromIndex(spalten) is { } c && Math.Abs(c.Bounds.Y - zeile) < 1)
            spalten++;
        return spalten;
    }

    private static Border? KachelVon(object? quelle) =>
        (quelle as Visual)?.GetSelfAndVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("fokus"));

    private static KlickModus ModusVon(KeyModifiers modifier) =>
        modifier.HasFlag(KeyModifiers.Shift) ? KlickModus.Shift
        : modifier.HasFlag(KeyModifiers.Control) ? KlickModus.Strg
        : KlickModus.Normal;

    private static RasterRichtung? RichtungVon(Key taste) => taste switch
    {
        Key.Left => RasterRichtung.Links,
        Key.Right => RasterRichtung.Rechts,
        Key.Up => RasterRichtung.Hoch,
        Key.Down => RasterRichtung.Runter,
        Key.Home => RasterRichtung.Anfang,
        Key.End => RasterRichtung.Ende,
        _ => null
    };

    private static KachelViewModel? KachelVonMenue(object? sender) =>
        (sender as Control)?.DataContext as KachelViewModel;

    private void OnKontextNachLinks(object? sender, RoutedEventArgs e) => Ansicht?.KachelDrehen(KachelVonMenue(sender), true);

    private void OnKontextNachRechts(object? sender, RoutedEventArgs e) => Ansicht?.KachelDrehen(KachelVonMenue(sender), false);

    private void OnKontextEntfernen(object? sender, RoutedEventArgs e) => Ansicht?.KachelEntfernen(KachelVonMenue(sender));
}
