using PdfArranger.Core.Modell;

namespace PdfArranger.Core.Dienste;

public sealed class Ladedienst(IPdfLesedienst lesedienst, IBlattPruefer pruefer, IMeldungsDienst meldungen) : ILadedienst
{
    private readonly IPdfLesedienst _lesedienst = lesedienst ?? throw new ArgumentNullException(nameof(lesedienst));
    private readonly IBlattPruefer _pruefer = pruefer ?? throw new ArgumentNullException(nameof(pruefer));
    private readonly IMeldungsDienst _meldungen = meldungen ?? throw new ArgumentNullException(nameof(meldungen));

    public async Task<LadeErgebnis> LadeAsync(Sammlung sammlung, IReadOnlyList<string> pfade, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(sammlung);
        ArgumentNullException.ThrowIfNull(pfade);

        var hinzugefuegt = 0;
        var leer = 0;
        var fehlerhaft = new List<string>();
        var ignoriert = new List<string>();

        foreach (var pfad in pfade)
        {
            ct.ThrowIfCancellationRequested();
            var name = Path.GetFileName(pfad);

            if (!IstPdf(pfad))
            {
                ignoriert.Add(name);
                _meldungen.Informieren($"{name}: keine PDF-Datei, ignoriert");
                continue;
            }

            try
            {
                // Pro Datei erst sammeln, dann übernehmen: eine fehlerhafte oder abgebrochene Datei hinterlässt keine Teilmenge.
                var neu = new List<Blatt>();
                var seiten = await _lesedienst.LeseSeitenzahlAsync(pfad, ct).ConfigureAwait(false);
                var leereInDatei = 0;
                for (var seite = 1; seite <= seiten; seite++)
                {
                    ct.ThrowIfCancellationRequested();
                    if (await _pruefer.IstLeerAsync(pfad, seite, ct).ConfigureAwait(false))
                        leereInDatei++;
                    else
                        neu.Add(new Blatt(pfad, seite));
                }

                foreach (var blatt in neu)
                    sammlung.Hinzufuegen(blatt);
                hinzugefuegt += neu.Count;
                leer += leereInDatei;
            }
            catch (PdfLeseException ex)
            {
                fehlerhaft.Add(ex.Dateiname);
                _meldungen.FehlerMelden(ex.Message);
            }
        }

        if (leer > 0)
            _meldungen.Informieren(leer == 1 ? "1 leeres Blatt übersprungen" : $"{leer} leere Blätter übersprungen");

        return new LadeErgebnis(hinzugefuegt, leer, fehlerhaft, ignoriert);
    }

    private static bool IstPdf(string pfad) =>
        string.Equals(Path.GetExtension(pfad), ".pdf", StringComparison.OrdinalIgnoreCase);
}
