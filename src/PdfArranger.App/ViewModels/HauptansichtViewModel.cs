using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>
/// Kachelraster der Hauptansicht in Ladereihenfolge. Vorschauen werden asynchron gerendert und je Zoomstufe
/// gecacht. Nach Änderungen der Sammlung ruft der Besitzer <see cref="Aktualisieren"/> auf.
/// </summary>
public sealed partial class HauptansichtViewModel : ObservableObject
{
    /// <summary>Kachelbreite bei 100 % Zoom in Pixeln.</summary>
    public const double BasisBreite = 150;

    private const double SeitenverhaeltnisHoehe = 297.0 / 210.0;
    private const int ParallelesRendern = 2;

    private readonly Sammlung _sammlung;
    private readonly IPdfLesedienst _lesedienst;
    private readonly IEinstellungenDienst _einstellungen;
    private readonly SemaphoreSlim _renderSlots = new(ParallelesRendern);
    private readonly Dictionary<(string Datei, int Seite, int Breite), Bilddaten> _cache = [];
    private int _cacheBreite;

    public HauptansichtViewModel(Sammlung sammlung, IPdfLesedienst lesedienst, IEinstellungenDienst einstellungen)
    {
        _sammlung = sammlung ?? throw new ArgumentNullException(nameof(sammlung));
        _lesedienst = lesedienst ?? throw new ArgumentNullException(nameof(lesedienst));
        _einstellungen = einstellungen ?? throw new ArgumentNullException(nameof(einstellungen));
        Kacheln = new ObservableCollection<KachelViewModel>();
        Kacheln.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IstLeer));
    }

    /// <summary>Keine Kacheln: Die Ansicht zeigt den Hinweis zum Laden.</summary>
    public bool IstLeer => Kacheln.Count == 0;

    /// <summary>Dateien werden gerade über das Fenster gezogen: Drop-Rahmen anzeigen.</summary>
    [ObservableProperty]
    private bool _istDropAktiv;

    /// <summary>Ab 50 % Zoom ist die Kachelbeschriftung sichtbar.</summary>
    public bool BeschriftungSichtbar => ZoomProzent >= 50;

    public ObservableCollection<KachelViewModel> Kacheln { get; }

    /// <summary>Hook für das Markieren per Klick (AP16): wird bei Klick auf eine Kachel ausgelöst.</summary>
    public event EventHandler<KachelKlickEventArgs>? KachelGeklickt;

    public int ZoomProzent { get; private set; } = Einstellungen.ZoomStandard;

    /// <summary>Zoom als Zahl für den Schieberegler; Setzen begrenzt und rastet auf 25er-Schritte.</summary>
    public double ZoomWert
    {
        get => ZoomProzent;
        set => ZoomSetzen((int)Math.Round(value));
    }

    public string ZoomText => $"{ZoomProzent} %";

    public double KachelBreite => BasisBreite * ZoomProzent / 100.0;

    public double KachelHoehe => KachelBreite * SeitenverhaeltnisHoehe;

    /// <summary>Lädt den gemerkten Zoom aus den Einstellungen (ohne ihn erneut zu speichern).</summary>
    public async Task InitialisierenAsync(CancellationToken ct = default)
    {
        var einstellungen = await _einstellungen.LadenAsync(ct);
        ZoomUebernehmen(einstellungen.ZoomProzent);
        Aktualisieren();
    }

    /// <summary>Begrenzt auf 25–300, rastet auf 25er-Schritte, merkt den Wert und passt die Kacheln an.</summary>
    public void ZoomSetzen(int prozent)
    {
        var gueltig = Begrenzen(prozent);
        if (gueltig == ZoomProzent)
        {
            OnPropertyChanged(nameof(ZoomWert)); // Regler zurück auf den gültigen Wert
            return;
        }
        ZoomUebernehmen(gueltig);
        Aktualisieren();
        _ = ZoomMerkenAsync(gueltig);
    }

    [RelayCommand]
    private void ZoomVergroessern() => ZoomSetzen(ZoomProzent + Einstellungen.ZoomSchritt);

    [RelayCommand]
    private void ZoomVerkleinern() => ZoomSetzen(ZoomProzent - Einstellungen.ZoomSchritt);

    [RelayCommand]
    private void KachelKlicken(KachelViewModel? kachel)
    {
        if (kachel is not null)
            KachelGeklickt?.Invoke(this, new KachelKlickEventArgs(kachel.Id));
    }

    /// <summary>Gleicht die Kacheln mit der Sammlung ab: Reihenfolge, Drehung, Markierungsnummern, Vorschauen.</summary>
    public void Aktualisieren()
    {
        var soll = _sammlung.Hauptansicht;
        var vorhanden = Kacheln.ToDictionary(k => k.Id);
        var sollIds = soll.Select(b => b.Id).ToHashSet();

        for (var i = Kacheln.Count - 1; i >= 0; i--)
        {
            if (sollIds.Contains(Kacheln[i].Id)) continue;
            Kacheln[i].VorschauLaufAbbrechen();
            Kacheln.RemoveAt(i);
        }

        for (var i = 0; i < soll.Count; i++)
        {
            var blatt = soll[i];
            var nummer = _sammlung.MarkierungsNummer(blatt.Id);
            if (vorhanden.TryGetValue(blatt.Id, out var kachel))
            {
                kachel.Aktualisieren(blatt, nummer);
                var aktuell = Kacheln.IndexOf(kachel);
                if (aktuell != i)
                    Kacheln.Move(aktuell, i);
            }
            else
            {
                kachel = new KachelViewModel(blatt);
                kachel.Aktualisieren(blatt, nummer);
                Kacheln.Insert(i, kachel);
            }
            kachel.Position = i + 1;
            GroesseSetzen(kachel);
            VorschauSicherstellen(kachel);
        }
    }

    private void ZoomUebernehmen(int prozent)
    {
        ZoomProzent = prozent;
        OnPropertyChanged(nameof(ZoomProzent));
        OnPropertyChanged(nameof(ZoomWert));
        OnPropertyChanged(nameof(ZoomText));
        OnPropertyChanged(nameof(BeschriftungSichtbar));
        OnPropertyChanged(nameof(KachelBreite));
        OnPropertyChanged(nameof(KachelHoehe));
    }

    private void GroesseSetzen(KachelViewModel kachel)
    {
        kachel.Breite = KachelBreite;
        kachel.Hoehe = KachelHoehe;
        kachel.BeschriftungSichtbar = BeschriftungSichtbar;
    }

    private static int Begrenzen(int prozent)
    {
        var geraster = (int)Math.Round(prozent / (double)Einstellungen.ZoomSchritt) * Einstellungen.ZoomSchritt;
        return Math.Clamp(geraster, Einstellungen.ZoomMinimum, Einstellungen.ZoomMaximum);
    }

    private async Task ZoomMerkenAsync(int prozent)
    {
        try
        {
            var aktuell = await _einstellungen.LadenAsync();
            await _einstellungen.SpeichernAsync(aktuell with { ZoomProzent = prozent });
        }
        catch (Exception)
        {
            // Nicht speicherbarer Zoom ist kein Grund, die Ansicht zu stören.
        }
    }

    /// <summary>Obergrenze der Render-Pixelbreite (Speicher bei Zoom 300 % mal Skalierung).</summary>
    public const int MaxRenderBreite = 2400;

    private double _skalierung = 1.0;

    /// <summary>Skalierungsfaktor des Bildschirms (Standard 1.0).</summary>
    public double Skalierung => _skalierung;

    /// <summary>
    /// Setzt den Skalierungsfaktor (HiDPI). Ungültige Werte werden ignoriert; bei Änderung wird neu gerendert.
    /// Die Kachelgröße in dp bleibt unverändert.
    /// </summary>
    public void SkalierungSetzen(double faktor)
    {
        if (double.IsNaN(faktor) || double.IsInfinity(faktor) || faktor <= 0 || faktor.Equals(_skalierung))
            return;
        _skalierung = faktor;
        _cache.Clear();
        _cacheBreite = 0;
        Aktualisieren();
    }

    private int RenderBreite =>
        Math.Clamp((int)Math.Round(KachelBreite * _skalierung), 1, MaxRenderBreite);

    private void VorschauSicherstellen(KachelViewModel kachel)
    {
        var breite = RenderBreite;
        if (_cacheBreite != breite)
        {
            _cache.Clear();
            _cacheBreite = breite;
        }

        var schluessel = (kachel.Blatt.Quelldatei, kachel.Blatt.Seitennummer, breite);
        if (_cache.TryGetValue(schluessel, out var bild))
        {
            kachel.AngeforderteBreite = breite;
            kachel.VorschauLaufAbbrechen();
            kachel.Vorschau = bild;
            kachel.VorschauFehlgeschlagen = false;
            return;
        }

        if (kachel.AngeforderteBreite == breite && !kachel.VorschauFehlgeschlagen)
            return;

        kachel.AngeforderteBreite = breite;
        kachel.NeuenVorschauLaufStarten(ct => VorschauLadenAsync(kachel, schluessel, ct));
    }

    private async Task VorschauLadenAsync(
        KachelViewModel kachel, (string Datei, int Seite, int Breite) schluessel, CancellationToken ct)
    {
        try
        {
            await _renderSlots.WaitAsync(ct);
            try
            {
                var bild = await _lesedienst.RendereSeiteAsync(schluessel.Datei, schluessel.Seite, schluessel.Breite, ct);
                ct.ThrowIfCancellationRequested();
                if (_cacheBreite == schluessel.Breite)
                    _cache[schluessel] = bild;
                kachel.Vorschau = bild;
                kachel.VorschauFehlgeschlagen = false;
            }
            finally
            {
                _renderSlots.Release();
            }
        }
        catch (OperationCanceledException)
        {
            // Kachel entfernt oder Zoom geändert: Ergebnis wird verworfen.
        }
        catch (Exception)
        {
            kachel.VorschauFehlgeschlagen = true;
        }
    }
}

/// <summary>Klick auf eine Kachel (Hook für AP16).</summary>
public sealed class KachelKlickEventArgs(BlattId id, KlickModus modus = KlickModus.Normal) : EventArgs
{
    public BlattId Id { get; } = id;

    public KlickModus Modus { get; } = modus;
}
