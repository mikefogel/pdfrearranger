namespace PdfArranger.Core.Dienste;

public interface IPdfLesedienst
{
    /// <summary>Anzahl der Seiten. Wirft <see cref="PdfLeseException"/> bei defekter oder passwortgeschützter Datei.</summary>
    Task<int> LeseSeitenzahlAsync(string pfad, CancellationToken ct = default);

    /// <summary>
    /// Rendert eine Seite (Nummer ab 1) ohne Nutzerdrehung auf die gewünschte Zielbreite in Pixeln;
    /// die Höhe folgt dem Seitenverhältnis. Wirft <see cref="PdfLeseException"/>.
    /// </summary>
    Task<Bilddaten> RendereSeiteAsync(string pfad, int seitennummer, int zielbreite, CancellationToken ct = default);
}
