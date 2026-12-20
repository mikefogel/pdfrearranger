using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PdfArranger.App.Logik;
using PdfArranger.Core.Dienste;
using PdfArranger.Core.Modell;

namespace PdfArranger.App.ViewModels;

/// <summary>
/// Sammelspalte: alle Blätter in Spaltenreihenfolge, Zähler, Abschnittsköpfe und Speichern-Schaltfläche.
/// Änderungen laufen über <see cref="MainWindowViewModel"/>; die Zeilen teilen sich Kacheln mit der Hauptansicht.
/// </summary>
public sealed partial class SammelspalteViewModel : ObservableObject
{
    public const string TooltipOhneMarkierung = "Zuerst Blätter markieren";
    public const string TooltipSpeichern = "Markierte Blätter speichern (Strg+S)";

    private readonly MainWindowViewModel _haupt;
    private readonly HauptansichtViewModel _ansicht;
    private readonly IEinstellungenDienst _einstellungen;

    public SammelspalteViewModel(MainWindowViewModel haupt, HauptansichtViewModel ansicht, IEinstellungenDienst einstellungen)
    {
        _haupt = haupt ?? throw new ArgumentNullException(nameof(haupt));
        _ansicht = ansicht ?? throw new ArgumentNullException(nameof(ansicht));
        _einstellungen = einstellungen ?? throw new ArgumentNullException(nameof(einstellungen));
        Eintraege = new ObservableCollection<SammelspaltenEintrag>();
        _haupt.ZustandGeaendert += (_, _) => Aktualisieren();
    }

    public ObservableCollection<SammelspaltenEintrag> Eintraege { get; }

    public string Titel => "Sammelspalte";

    public string ZaehlerText => $"{_haupt.AnzahlMarkiert} von {_haupt.AnzahlBlaetter} markiert";

    public bool IstLeer => Eintraege.Count == 0;

    public bool HatMarkierung => _haupt.HatMarkierung;

    public string SpeichernTooltip => HatMarkierung ? TooltipSpeichern : TooltipOhneMarkierung;

    /// <summary>Dasselbe wie „Datei → Markierte Blätter speichern…“.</summary>
    public IAsyncRelayCommand SpeichernCommand => _haupt.MarkierteBlaetterSpeichernCommand;

    /// <summary>Gemerkte Breite der Spalte in dp.</summary>
    [ObservableProperty]
    private double _breite = Einstellungen.SammelspalteBreiteStandard;

    public async Task InitialisierenAsync(CancellationToken ct = default)
    {
        var einstellungen = await _einstellungen.LadenAsync(ct);
        Breite = einstellungen.SammelspalteBreite;
        Aktualisieren();
    }

    /// <summary>Merkt die vom Nutzer eingestellte Breite (begrenzt auf 240 bis 800) in den Einstellungen.</summary>
    public async Task BreiteMerkenAsync(double breite)
    {
        if (double.IsNaN(breite) || double.IsInfinity(breite))
            return;
        var gueltig = (int)Math.Round(Math.Clamp(
            breite, Einstellungen.SammelspalteBreiteMinimum, Einstellungen.SammelspalteBreiteMaximum));
        Breite = gueltig;
        try
        {
            var aktuell = await _einstellungen.LadenAsync();
            await _einstellungen.SpeichernAsync(aktuell with { SammelspalteBreite = gueltig });
        }
        catch (Exception)
        {
            // Nicht speicherbare Breite stört die Ansicht nicht.
        }
    }

    /// <summary>Klick, Strg+Klick, Shift+Klick oder Tastenbetätigung auf eine Zeile (Logik der Hauptansicht).</summary>
    public void EintragAktivieren(SammelspaltenEintrag? eintrag, KlickModus modus)
    {
        if (eintrag is not null)
            _haupt.KachelKlick(eintrag.Id, modus);
    }

    /// <summary>Verschiebt ein Blatt in die Lücke <paramref name="einfuegeindex"/> (0..Anzahl, vor der Zeile mit diesem Index).</summary>
    public bool BlattEinfuegen(BlattId id, int einfuegeindex)
    {
        var quelle = Eintraege.ToList().FindIndex(e => e.Id == id);
        if (quelle < 0 || einfuegeindex < 0 || einfuegeindex > Eintraege.Count)
            return false;
        var ziel = EinfuegePosition.Zielindex(quelle, einfuegeindex);
        if (ziel == quelle)
            return false;
        _haupt.Sammlung.Verschieben(id, ziel);
        _haupt.SammlungGeaendert();
        return true;
    }

    /// <summary>Tastaturalternative (Alt+Pfeil): Blatt um eine Zeile nach oben (-1) oder unten (+1).</summary>
    public bool BlattVerschieben(BlattId id, int richtung)
    {
        var quelle = Eintraege.ToList().FindIndex(e => e.Id == id);
        var ziel = quelle + Math.Sign(richtung);
        if (quelle < 0 || Math.Sign(richtung) == 0 || ziel < 0 || ziel >= Eintraege.Count)
            return false;
        _haupt.Sammlung.Verschieben(id, ziel);
        _haupt.SammlungGeaendert();
        return true;
    }

    /// <summary>Gleicht die Zeilen mit der Spaltenreihenfolge der Sammlung ab.</summary>
    public void Aktualisieren()
    {
        var blaetter = _haupt.Sammlung.Blaetter;
        var kacheln = _ansicht.Kacheln.ToDictionary(k => k.Id);
        var soll = blaetter.Where(b => kacheln.ContainsKey(b.Id)).Select(b => kacheln[b.Id]).ToList();
        var sollIds = soll.Select(k => k.Id).ToHashSet();
        var vorhanden = Eintraege.ToDictionary(e => e.Id);

        for (var i = Eintraege.Count - 1; i >= 0; i--)
            if (!sollIds.Contains(Eintraege[i].Id))
                Eintraege.RemoveAt(i);

        for (var i = 0; i < soll.Count; i++)
        {
            if (vorhanden.TryGetValue(soll[i].Id, out var eintrag))
            {
                var aktuell = Eintraege.IndexOf(eintrag);
                if (aktuell != i)
                    Eintraege.Move(aktuell, i);
            }
            else
            {
                eintrag = new SammelspaltenEintrag(soll[i], _haupt.BlattDrehen, _haupt.BlattEntfernen);
                Eintraege.Insert(i, eintrag);
            }
            eintrag.Position = i + 1;
            eintrag.MarkierungGeaendert();
        }

        var koepfe = SammelspalteAbschnitte.Koepfe(Eintraege.Select(e => e.Kachel.IstMarkiert).ToList());
        for (var i = 0; i < Eintraege.Count; i++)
            Eintraege[i].AbschnittKopf = koepfe[i];

        OnPropertyChanged(nameof(ZaehlerText));
        OnPropertyChanged(nameof(IstLeer));
        OnPropertyChanged(nameof(HatMarkierung));
        OnPropertyChanged(nameof(SpeichernTooltip));
    }
}
