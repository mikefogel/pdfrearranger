using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PdfArranger.Tests.Pdf;

/// <summary>Erzeugt kleine Test-PDFs im Speicher (kein externes Werkzeug nötig).</summary>
internal static class TestPdfs
{
    private static readonly byte[] Auffuellung =
    [
        0x28, 0xBF, 0x4E, 0x5E, 0x4E, 0x75, 0x8A, 0x41, 0x64, 0x00, 0x4E, 0x56, 0xFF, 0xFA, 0x01, 0x08,
        0x2E, 0x2E, 0x00, 0xB6, 0xD0, 0x68, 0x3E, 0x80, 0x2F, 0x0C, 0xA9, 0xFE, 0x64, 0x53, 0x69, 0x7A,
    ];

    /// <summary>Seiten (Breite, Höhe in pt); jede Seite zeigt ein schwarzes Rechteck links oben.</summary>
    public static byte[] Normal(params (int Breite, int Hoehe)[] seiten) => Bauen(seiten, verschluesselung: null);

    public static byte[] Defekt() => Encoding.ASCII.GetBytes("%PDF-1.4\nkein gültiger Inhalt\n");

    /// <summary>RC4-40-verschlüsselt (V1/R2) mit Benutzerkennwort; ohne Kennwort nicht zu öffnen.</summary>
    public static byte[] Passwortgeschuetzt(string benutzerKennwort) =>
        Bauen([(200, 300)], verschluesselung: benutzerKennwort);

    private static byte[] Bauen((int Breite, int Hoehe)[] seiten, string? verschluesselung)
    {
        var objekte = new List<string>();
        var kids = string.Join(" ", Enumerable.Range(0, seiten.Length).Select(i => $"{3 + i * 2} 0 R"));
        objekte.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objekte.Add($"<< /Type /Pages /Kids [{kids}] /Count {seiten.Length} >>");
        const string inhalt = "0 0 0 rg 10 10 80 40 re f";
        for (var i = 0; i < seiten.Length; i++)
        {
            var (b, h) = seiten[i];
            objekte.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {b} {h}] /Contents {4 + i * 2} 0 R >>");
            objekte.Add($"<< /Length {inhalt.Length} >>\nstream\n{inhalt}\nendstream");
        }

        var id = new byte[16];
        string trailerExtra = "";
        if (verschluesselung is not null)
        {
            var (o, u) = Schluessel(verschluesselung, "besitzer", id, permissions: -4);
            objekte.Add($"<< /Filter /Standard /V 1 /R 2 /O <{Convert.ToHexString(o)}> /U <{Convert.ToHexString(u)}> /P -4 >>");
            trailerExtra = $" /Encrypt {objekte.Count} 0 R /ID [<{Convert.ToHexString(id)}> <{Convert.ToHexString(id)}>]";
        }

        var sb = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objekte.Count; i++)
        {
            offsets.Add(sb.Length);
            sb.Append(CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objekte[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append(CultureInfo.InvariantCulture, $"xref\n0 {objekte.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append(CultureInfo.InvariantCulture, $"{o:D10} 00000 n \n");
        sb.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objekte.Count + 1} /Root 1 0 R{trailerExtra} >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }

    private static (byte[] O, byte[] U) Schluessel(string benutzer, string besitzer, byte[] id, int permissions)
    {
        var o = Rc4(MD5.HashData(Auffuellen(besitzer))[..5], Auffuellen(benutzer));
        var p = BitConverter.GetBytes(permissions);
        var key = MD5.HashData(Auffuellen(benutzer).Concat(o).Concat(p).Concat(id).ToArray())[..5];
        return (o, Rc4(key, Auffuellung));
    }

    private static byte[] Auffuellen(string kennwort) =>
        Encoding.Latin1.GetBytes(kennwort).Concat(Auffuellung).Take(32).ToArray();

    private static byte[] Rc4(byte[] key, byte[] daten)
    {
        var s = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        for (int i = 0, j = 0; i < 256; i++)
        {
            j = (j + s[i] + key[i % key.Length]) & 255;
            (s[i], s[j]) = (s[j], s[i]);
        }
        var aus = new byte[daten.Length];
        for (int n = 0, i = 0, j = 0; n < daten.Length; n++)
        {
            i = (i + 1) & 255;
            j = (j + s[i]) & 255;
            (s[i], s[j]) = (s[j], s[i]);
            aus[n] = (byte)(daten[n] ^ s[(s[i] + s[j]) & 255]);
        }
        return aus;
    }
}
