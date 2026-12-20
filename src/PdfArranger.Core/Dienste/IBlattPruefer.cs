namespace PdfArranger.Core.Dienste;

/// <summary>Erkennt leere Blätter (kein sichtbarer Inhalt, auch Rauschen/Grauschleier/Scanränder gelten als leer).</summary>
public interface IBlattPruefer
{
    /// <summary>
    /// Prüft eine Seite (Nummer ab 1). Im Zweifel gilt das Blatt als NICHT leer.
    /// Wirft <see cref="PdfLeseException"/> bei defekter oder passwortgeschützter Datei.
    /// </summary>
    Task<bool> IstLeerAsync(string pfad, int seitennummer, CancellationToken ct = default);
}
