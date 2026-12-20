using PdfArranger.Core.Dienste;

namespace PdfArranger.Tests.Fakes;

public sealed class FakeDateiDialogDienst : IDateiDialogDienst
{
    public IReadOnlyList<string> GewaehlteDateien { get; set; } = [];

    /// <summary>Antwort des Speichern-Dialogs; null = Abbruch. Ohne <see cref="GespeicherteEntfernen"/> gilt die Vorbelegung.</summary>
    public string? Zieldatei { get; set; }

    public bool? GespeicherteEntfernen { get; set; }

    public bool? ZuletztVorbelegt { get; private set; }

    public Task<IReadOnlyList<string>> PdfDateienWaehlenAsync(CancellationToken ct = default) =>
        Task.FromResult(GewaehlteDateien);

    public Task<SpeicherAuswahl?> ZielDateiWaehlenAsync(bool entfernenVorbelegt, CancellationToken ct = default)
    {
        ZuletztVorbelegt = entfernenVorbelegt;
        SpeicherAuswahl? ergebnis = Zieldatei is null
            ? null
            : new SpeicherAuswahl(Zieldatei, GespeicherteEntfernen ?? entfernenVorbelegt);
        return Task.FromResult(ergebnis);
    }
}
