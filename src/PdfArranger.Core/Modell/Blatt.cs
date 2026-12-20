namespace PdfArranger.Core.Modell;

/// <summary>Eine Seite aus einer geladenen PDF-Datei. Unveränderlich; Änderungen liefern ein neues Blatt mit gleicher Id.</summary>
public sealed class Blatt : IEquatable<Blatt>
{
    public Blatt(string quelldatei, int seitennummer, Drehung drehung = default, BlattId? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(quelldatei);
        ArgumentOutOfRangeException.ThrowIfLessThan(seitennummer, 1);
        if (id is { Wert: var wert } && wert == Guid.Empty)
            throw new ArgumentException("Id darf nicht leer sein.", nameof(id));

        Quelldatei = quelldatei;
        Seitennummer = seitennummer;
        Drehung = drehung;
        Id = id ?? BlattId.Neu();
    }

    public BlattId Id { get; }

    /// <summary>Pfad der Quelldatei.</summary>
    public string Quelldatei { get; }

    /// <summary>Seitennummer in der Quelldatei, beginnend bei 1.</summary>
    public int Seitennummer { get; }

    /// <summary>Vom Nutzer gesetzte Drehung (ohne die Drehung der Quelle).</summary>
    public Drehung Drehung { get; }

    public Blatt MitDrehung(Drehung drehung) => new(Quelldatei, Seitennummer, drehung, Id);

    public Blatt NachLinksGedreht() => MitDrehung(Drehung.NachLinks());

    public Blatt NachRechtsGedreht() => MitDrehung(Drehung.NachRechts());

    public bool Equals(Blatt? other) =>
        other is not null && Id == other.Id && Quelldatei == other.Quelldatei
        && Seitennummer == other.Seitennummer && Drehung == other.Drehung;

    public override bool Equals(object? obj) => Equals(obj as Blatt);

    public override int GetHashCode() => HashCode.Combine(Id, Quelldatei, Seitennummer, Drehung);
}
