using System.Runtime.InteropServices;
using PDFiumCore;
using PdfArranger.Core.Dienste;

namespace PdfArranger.Pdf;

/// <summary>
/// <see cref="IPdfLesedienst"/> auf Basis von PDFium. PDFium ist nicht thread-sicher; alle Aufrufe
/// werden daher prozessweit serialisiert und laufen auf dem Thread-Pool.
/// </summary>
public sealed class PdfiumLesedienst : IPdfLesedienst
{
    private const int FehlerPasswort = 4;
    private const int RenderMitAnmerkungen = 0x01;
    private const uint Weiss = 0xFFFFFFFF;

    public Task<int> LeseSeitenzahlAsync(string pfad, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pfad);
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            lock (PdfiumLaufzeit.Sperre)
            {
                using var dokument = Dokument.Oeffnen(pfad);
                return fpdfview.FPDF_GetPageCount(dokument.Handle);
            }
        }, ct);
    }

    public Task<Bilddaten> RendereSeiteAsync(string pfad, int seitennummer, int zielbreite, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pfad);
        ArgumentOutOfRangeException.ThrowIfLessThan(seitennummer, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(zielbreite, 1);
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            lock (PdfiumLaufzeit.Sperre)
            {
                using var dokument = Dokument.Oeffnen(pfad);
                if (seitennummer > fpdfview.FPDF_GetPageCount(dokument.Handle))
                    throw new ArgumentOutOfRangeException(nameof(seitennummer), seitennummer, "Seite existiert nicht.");
                return Rendern(dokument, pfad, seitennummer, zielbreite);
            }
        }, ct);
    }

    private static Bilddaten Rendern(Dokument dokument, string pfad, int seitennummer, int zielbreite)
    {
        var seite = fpdfview.FPDF_LoadPage(dokument.Handle, seitennummer - 1)
            ?? throw new PdfLeseException(Path.GetFileName(pfad), PdfFehlerGrund.Defekt);
        try
        {
            var breitePt = fpdfview.FPDF_GetPageWidthF(seite);
            var hoehePt = fpdfview.FPDF_GetPageHeightF(seite);
            if (!(breitePt > 0) || !(hoehePt > 0))
                throw new PdfLeseException(Path.GetFileName(pfad), PdfFehlerGrund.Defekt);

            var hoehe = Math.Max(1, (int)Math.Round(zielbreite * (double)hoehePt / breitePt));
            var bitmap = fpdfview.FPDFBitmapCreate(zielbreite, hoehe, 1)
                ?? throw new PdfLeseException(Path.GetFileName(pfad), PdfFehlerGrund.Defekt);
            try
            {
                fpdfview.FPDFBitmapFillRect(bitmap, 0, 0, zielbreite, hoehe, Weiss);
                fpdfview.FPDF_RenderPageBitmap(bitmap, seite, 0, 0, zielbreite, hoehe, 0, RenderMitAnmerkungen);
                return Kopieren(bitmap, zielbreite, hoehe);
            }
            finally
            {
                fpdfview.FPDFBitmapDestroy(bitmap);
            }
        }
        finally
        {
            fpdfview.FPDF_ClosePage(seite);
        }
    }

    private static Bilddaten Kopieren(FpdfBitmapT bitmap, int breite, int hoehe)
    {
        var stride = fpdfview.FPDFBitmapGetStride(bitmap);
        var quelle = fpdfview.FPDFBitmapGetBuffer(bitmap);
        var zeile = breite * Bilddaten.BytesProPixel;
        var pixel = new byte[zeile * hoehe];
        for (var y = 0; y < hoehe; y++)
            Marshal.Copy(quelle + y * stride, pixel, y * zeile, zeile);
        return new Bilddaten(breite, hoehe, pixel);
    }

    /// <summary>Geöffnetes Dokument; hält die Dateibytes gepinnt, solange PDFium darauf zugreift.</summary>
    internal sealed class Dokument : IDisposable
    {
        private GCHandle _pin;

        private Dokument(FpdfDocumentT handle, GCHandle pin)
        {
            Handle = handle;
            _pin = pin;
        }

        public FpdfDocumentT Handle { get; }

        public static Dokument Oeffnen(string pfad)
        {
            PdfiumLaufzeit.Sicherstellen();
            var name = Path.GetFileName(pfad);
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(pfad);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new PdfLeseException(name, PdfFehlerGrund.Defekt, e);
            }
            if (bytes.Length == 0)
                throw new PdfLeseException(name, PdfFehlerGrund.Defekt);

            var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            var handle = fpdfview.FPDF_LoadMemDocument64(pin.AddrOfPinnedObject(), (ulong)bytes.Length, null);
            if (handle is null)
            {
                var fehler = (int)fpdfview.FPDF_GetLastError();
                pin.Free();
                throw new PdfLeseException(name,
                    fehler == FehlerPasswort ? PdfFehlerGrund.PasswortGeschuetzt : PdfFehlerGrund.Defekt);
            }
            return new Dokument(handle, pin);
        }

        public void Dispose()
        {
            fpdfview.FPDF_CloseDocument(Handle);
            _pin.Free();
        }
    }
}

internal static class PdfiumLaufzeit
{
    public static readonly object Sperre = new();
    private static bool _initialisiert;

    /// <summary>Initialisiert PDFium einmalig. Aufruf nur unter <see cref="Sperre"/>.</summary>
    public static void Sicherstellen()
    {
        if (_initialisiert) return;
        fpdfview.FPDF_InitLibrary();
        _initialisiert = true;
    }
}
