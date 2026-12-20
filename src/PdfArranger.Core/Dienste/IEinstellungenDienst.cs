namespace PdfArranger.Core.Dienste;

public interface IEinstellungenDienst
{
    /// <summary>Liefert die gespeicherten Einstellungen oder <see cref="Einstellungen.Standard"/> beim ersten Start.</summary>
    Task<Einstellungen> LadenAsync(CancellationToken ct = default);

    Task SpeichernAsync(Einstellungen einstellungen, CancellationToken ct = default);
}
