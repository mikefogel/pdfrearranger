using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PdfArranger.App.Logik;
using PdfArranger.App.ViewModels;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.Views;

/// <summary>Reine View-Logik der Sammelspalte: Zeigerklick, Tastaturfokus und Kontextmenü leiten ans ViewModel weiter.</summary>
public partial class SammelspalteView : UserControl
{
    public SammelspalteView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, ZeileGedrueckt, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(KeyDownEvent, TasteGedrueckt);
        AddHandler(PointerMovedEvent, ZeigerBewegt, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, ZeigerLosgelassen, RoutingStrategies.Bubble, handledEventsToo: true);
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, ZiehenUeber);
        AddHandler(DragDrop.DragLeaveEvent, ZiehenVerlassen);
        AddHandler(DragDrop.DropEvent, Ablegen);
        _scrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _scrollTimer.Tick += (_, _) => AutoScrollen();
    }

    /// <summary>Eigenes Datenformat: Datei-Drops (Laden) und Spalten-interne Drags bleiben so getrennt.</summary>
    public const string ZiehFormat = "PdfArranger.Sammelspalte.Blatt";

    private const double ZiehSchwelle = 6;
    private const double RandScrollZone = 36;
    private const double MaxScrollSchritt = 18;

    private readonly DispatcherTimer _scrollTimer;
    private SammelspaltenEintrag? _ziehKandidat;
    private Point _ziehStart;
    private Border? _gezogeneZeile;
    private double _letzteScrollerY = double.NaN;

    private void ZeigerBewegt(object? sender, PointerEventArgs e)
    {
        if (_ziehKandidat is not { } eintrag || _gezogeneZeile is not null)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _ziehKandidat = null;
            return;
        }
        var abstand = e.GetPosition(this) - _ziehStart;
        if (Math.Abs(abstand.X) < ZiehSchwelle && Math.Abs(abstand.Y) < ZiehSchwelle)
            return;
        _ = ZiehenStartenAsync(eintrag, e);
    }

    private void ZeigerLosgelassen(object? sender, PointerReleasedEventArgs e)
    {
        if (_gezogeneZeile is null)
            _ziehKandidat = null;
    }

    private async Task ZiehenStartenAsync(SammelspaltenEintrag eintrag, PointerEventArgs e)
    {
        _ziehKandidat = null;
        _gezogeneZeile = ZeileFuer(eintrag);
        _gezogeneZeile?.Classes.Add("gezogen");
        _scrollTimer.Start();
        try
        {
            var daten = new DataObject();
            daten.Set(ZiehFormat, eintrag.Id.Wert.ToString());
            await DragDrop.DoDragDrop(e, daten, DragDropEffects.Move);
        }
        finally
        {
            ZiehenBeenden();
        }
    }

    private void ZiehenBeenden()
    {
        _scrollTimer.Stop();
        _letzteScrollerY = double.NaN;
        Einfuegemarke.IsVisible = false;
        _gezogeneZeile?.Classes.Remove("gezogen");
        _gezogeneZeile = null;
        _ziehKandidat = null;
    }

    private static bool IstSpaltenDrag(DragEventArgs e) => e.Data.Contains(ZiehFormat);

    private void ZiehenUeber(object? sender, DragEventArgs e)
    {
        if (!IstSpaltenDrag(e) || Spalte is null)
            return;
        e.DragEffects = DragDropEffects.Move;
        e.Handled = true;
        _letzteScrollerY = e.GetPosition(Scroller).Y;
        MarkeAktualisieren(e.GetPosition(MarkenEbene).Y);
    }

    private void ZiehenVerlassen(object? sender, RoutedEventArgs e)
    {
        Einfuegemarke.IsVisible = false;
        _letzteScrollerY = double.NaN;
    }

    private void Ablegen(object? sender, DragEventArgs e)
    {
        if (!IstSpaltenDrag(e) || Spalte is not { } spalte)
            return;
        e.Handled = true;
        Einfuegemarke.IsVisible = false;
        if (e.Data.Get(ZiehFormat) is not string text || !Guid.TryParse(text, out var guid))
            return;
        var id = new BlattId(guid);
        var index = EinfuegeindexBei(e.GetPosition(MarkenEbene).Y);
        if (spalte.BlattEinfuegen(id, index))
            FokusNachVerschieben(spalte, id);
    }

    private IReadOnlyList<ZeilenLage> Zeilenlagen()
    {
        var lagen = new List<ZeilenLage>(Liste.ItemCount);
        for (var i = 0; i < Liste.ItemCount; i++)
        {
            if (Liste.ContainerFromIndex(i) is not { } container
                || container.TranslatePoint(default, MarkenEbene) is not { } oben)
                return lagen; // noch nicht gebaut: nur das Vorhandene zählt
            lagen.Add(new ZeilenLage(oben.Y, container.Bounds.Height));
        }
        return lagen;
    }

    private int EinfuegeindexBei(double y) => EinfuegePosition.Einfuegeindex(Zeilenlagen(), y);

    private void MarkeAktualisieren(double y)
    {
        var lagen = Zeilenlagen();
        var index = EinfuegePosition.Einfuegeindex(lagen, y);
        var quelle = _gezogeneZeile?.DataContext is SammelspaltenEintrag e && Spalte is { } s ? s.Eintraege.IndexOf(e) : -1;
        if (lagen.Count == 0 || (quelle >= 0 && EinfuegePosition.Zielindex(quelle, index) == quelle))
        {
            Einfuegemarke.IsVisible = false; // gleiche Position: keine Änderung, keine Marke
            return;
        }
        Einfuegemarke.Width = Math.Max(0, MarkenEbene.Bounds.Width);
        Canvas.SetTop(Einfuegemarke, EinfuegePosition.MarkeY(lagen, index) - Einfuegemarke.Height / 2);
        Canvas.SetLeft(Einfuegemarke, 0);
        Einfuegemarke.IsVisible = true;
    }

    // Auto-Scroll: nahe am oberen/unteren Rand der Scrollfläche, solange gezogen wird.
    private void AutoScrollen()
    {
        if (double.IsNaN(_letzteScrollerY))
            return;
        var hoehe = Scroller.Bounds.Height;
        double schritt = 0;
        if (_letzteScrollerY < RandScrollZone)
            schritt = -MaxScrollSchritt * Math.Clamp((RandScrollZone - _letzteScrollerY) / RandScrollZone, 0.1, 1);
        else if (_letzteScrollerY > hoehe - RandScrollZone)
            schritt = MaxScrollSchritt * Math.Clamp((_letzteScrollerY - (hoehe - RandScrollZone)) / RandScrollZone, 0.1, 1);
        if (schritt == 0)
            return;
        var max = Math.Max(0, Scroller.Extent.Height - Scroller.Viewport.Height);
        Scroller.Offset = new Vector(Scroller.Offset.X, Math.Clamp(Scroller.Offset.Y + schritt, 0, max));
        MarkeAktualisieren(_letzteScrollerY + 0); // Marke nachführen (Koordinaten der Ebene = Scroller-Koordinaten)
    }

    private Border? ZeileFuer(SammelspaltenEintrag eintrag)
    {
        if (Spalte is not { } spalte)
            return null;
        var index = spalte.Eintraege.IndexOf(eintrag);
        return index >= 0 && Liste.ContainerFromIndex(index) is { } container
            ? container.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("zeile"))
            : null;
    }

    // Nach dem Verschieben bleibt der Fokus auf dem Blatt (Container können neu gebaut werden).
    private void FokusNachVerschieben(SammelspalteViewModel spalte, BlattId id) =>
        Dispatcher.UIThread.Post(() =>
        {
            if (spalte.Eintraege.FirstOrDefault(e => e.Id == id) is { } eintrag && ZeileFuer(eintrag) is { } zeile)
            {
                zeile.BringIntoView();
                zeile.Focus(NavigationMethod.Directional);
            }
        }, DispatcherPriority.Background);

    private SammelspalteViewModel? Spalte => DataContext as SammelspalteViewModel;

    private void ZeileGedrueckt(object? sender, PointerPressedEventArgs e)
    {
        if (Spalte is not { } spalte || ZeileVon(e.Source) is not { } zeile)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || IstInSchaltflaeche(e.Source))
            return;

        zeile.Focus();
        if (IstZiehgriff(e.Source))
        {
            // Nur Ziehen vorbereiten; ein bloßer Klick auf den Griff markiert nicht.
            _ziehKandidat = zeile.DataContext as SammelspaltenEintrag;
            _ziehStart = e.GetPosition(this);
            return;
        }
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

        if (e.KeyModifiers == KeyModifiers.Alt && e.Key is Key.Up or Key.Down)
        {
            if (spalte.BlattVerschieben(eintrag.Id, e.Key == Key.Up ? -1 : 1))
                FokusNachVerschieben(spalte, eintrag.Id);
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

    private static bool IstZiehgriff(object? quelle) =>
        (quelle as Visual)?.GetSelfAndVisualAncestors().OfType<Border>().Any(b => b.Classes.Contains("ziehgriff")) == true;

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
