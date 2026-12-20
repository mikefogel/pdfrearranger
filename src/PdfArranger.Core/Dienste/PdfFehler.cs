namespace PdfArranger.Core.Dienste;

public enum PdfFehlerGrund
{
    Defekt,
    PasswortGeschuetzt,
}

/// <summary>Eine PDF-Datei kann nicht gelesen werden; enthält den Dateinamen für die Meldung.</summary>
public sealed class PdfLeseException : Exception
{
    public PdfLeseException(string dateiname, PdfFehlerGrund grund, Exception? innere = null)
        : base($"{dateiname}: {Beschreibung(grund)}", innere)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dateiname);
        Dateiname = dateiname;
        Grund = grund;
    }

    public string Dateiname { get; }

    public PdfFehlerGrund Grund { get; }

    private static string Beschreibung(PdfFehlerGrund grund) => grund switch
    {
        PdfFehlerGrund.PasswortGeschuetzt => "PDF ist passwortgeschützt",
        _ => "PDF ist defekt",
    };
}

/// <summary>Die Ausgabedatei konnte nicht geschrieben werden.</summary>
public sealed class PdfSchreibException(string zieldatei, string meldung, Exception? innere = null)
    : Exception($"{zieldatei}: {meldung}", innere)
{
    public string Zieldatei { get; } = zieldatei;
}
