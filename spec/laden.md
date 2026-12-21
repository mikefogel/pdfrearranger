# Laden von PDF-Dateien

## Verhalten
- PDF-Dateien lassen sich auf zwei Wegen laden:
  1. Menü „Datei → PDF laden…“ (Dateidialog, Mehrfachauswahl möglich).
  2. Drag & Drop von Dateien in das Programmfenster.
- Laden ist **jederzeit** möglich, auch wenn bereits Blätter geladen sind. Neue Blätter werden **hinten angehängt**; vorhandene Blätter, Markierungen und die Sammelspalte bleiben unverändert.
- Dieselbe Datei darf mehrfach geladen werden (ergibt weitere Blätter).
- Nach dem Laden erscheinen alle Blätter der Datei in der Hauptansicht und in der Sammelspalte.
- Andere Dateitypen beim Drop werden ignoriert, mit kurzer Meldung.
- Defekte oder passwortgeschützte PDFs: Fehlermeldung mit Dateiname, die übrigen Dateien werden weiter geladen.

## Leere Blätter
- Das Entfernen leerer Blätter ist immer aktiv und nicht abschaltbar.
- Beim Laden werden leere Blätter erkannt und **nicht übernommen**.
- Ein Blatt gilt als leer, wenn es keinen sichtbaren Inhalt hat (kein Text, keine Vektorgrafik; weiße Fläche allein ist leer).
- Auch **Scans, die nur Rauschen enthalten** (Bildrauschen, leichter Grauschleier, Scanränder ohne echten Inhalt), gelten als leer. Die Erkennung beurteilt daher das gerenderte Bild mit Toleranz, nicht nur die PDF-Struktur.
- Nach dem Laden wird angezeigt, wie viele Blätter entfernt wurden (z. B. „3 leere Blätter übersprungen“).

## Offen
- Genaue Toleranzschwelle der Rauscherkennung (wird bei der Umsetzung anhand von Beispielscans festgelegt). Leitlinie: Die Schwelle ist **eher niedrig** angesetzt, damit nie ein Blatt mit echtem Inhalt als leer entfernt wird. Übersehene leere Blätter werden bei Bedarf manuell markiert und gelöscht.

## Umsetzung der Leer-Erkennung (AP8)
- `IBlattPruefer` (Core); Implementierung `PdfiumBlattPruefer` (Pdf): Seite ohne Seitenobjekte und ohne Annotationen gilt sofort als leer (Strukturprüfung über PDFium); sonst entscheidet die Bildprüfung (`BildPruefer`, plattformunabhängig) auf dem gerenderten Bild. Vorhandene Objekte allein machen ein Blatt nicht zum Inhalt (z. B. weißer Text).
- Bildprüfung: Hintergrund = Median-Helligkeit; Tinte = Abweichung ≥ Kontrast; Randstreifen wird ignoriert; Inhalt = zusammenhängender Tintenfleck ≥ Mindestgröße. Vorläufige Standardwerte (`BlattPruefOptionen`): Kontrast 48, Fleck 12 Pixel, Rand 6 %, Renderbreite 800. Endgültige Kalibrierung: AP9.

## Start mit Dateien (Kommandozeile)
- Werden beim Start PDF-Dateien als Argumente übergeben (z. B. „Öffnen mit“ im Dateimanager oder per Skript), lädt das Programm sie wie bei „PDF laden…“. Nicht-PDF-Argumente werden mit Meldung ignoriert.
