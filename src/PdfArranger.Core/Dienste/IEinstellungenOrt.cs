namespace PdfArranger.Core.Dienste;

/// <summary>Legt fest, in welcher Datei die Einstellungen liegen (austauschbar für Tests).</summary>
public interface IEinstellungenOrt
{
    string DateiPfad { get; }
}

/// <summary>Plattformüblicher Benutzerordner: Windows %APPDATA%, Linux XDG_CONFIG_HOME bzw. ~/.config.</summary>
public sealed class BenutzerordnerEinstellungenOrt : IEinstellungenOrt
{
    public const string AnwendungsOrdner = "PdfArranger";
    public const string Dateiname = "einstellungen.json";

    public string DateiPfad { get; } = Ermitteln();

    private static string Ermitteln()
    {
        // ApplicationData: Windows = %APPDATA%, Linux = $XDG_CONFIG_HOME bzw. ~/.config.
        var basis = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(basis))
            basis = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        return Path.Combine(basis, AnwendungsOrdner, Dateiname);
    }
}
