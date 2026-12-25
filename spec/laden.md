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
- Gegenprobe der Toleranzschwelle mit echten Scans des Nutzers (AP9 bleibt offen). Stand: Die Schwelle ist anhand künstlich erzeugter Scans kalibriert (AP9a, siehe unten). Leitlinie: Die Schwelle ist **eher niedrig** angesetzt, damit nie ein Blatt mit echtem Inhalt als leer entfernt wird. Übersehene leere Blätter werden bei Bedarf manuell markiert und gelöscht.

## Umsetzung der Leer-Erkennung (AP8)
- `IBlattPruefer` (Core); Implementierung `PdfiumBlattPruefer` (Pdf): Seite ohne Seitenobjekte und ohne Annotationen gilt sofort als leer (Strukturprüfung über PDFium); sonst entscheidet die Bildprüfung (`BildPruefer`, plattformunabhängig) auf dem gerenderten Bild. Vorhandene Objekte allein machen ein Blatt nicht zum Inhalt (z. B. weißer Text).
- Bildprüfung: Hintergrund = Median-Helligkeit; Tinte = Abweichung ≥ Kontrast; Randstreifen wird ignoriert; Inhalt = zusammenhängender Tintenfleck ≥ Mindestgröße. Standardwerte (`BlattPruefOptionen`, kalibriert in AP9a): Kontrast 24, Fleck 8 Pixel, Rand 3 %, Renderbreite 800.

## Start mit Dateien (Kommandozeile)
- Werden beim Start PDF-Dateien als Argumente übergeben (z. B. „Öffnen mit“ im Dateimanager oder per Skript), lädt das Programm sie wie bei „PDF laden…“. Nicht-PDF-Argumente werden mit Meldung ignoriert.

## Kalibrierung der Schwelle (AP9a)
- Grundlage: 271 künstlich erzeugte Scans (Renderbreite 800): 96 leere Seiten (Rauschen, Salz und Pfeffer, Grauschleier, Randschatten, Staub, Fasern, Schräglage mit dunklem Scannerbett, JPEG-Artefakte, Papiertextur, Durchscheinen der Rückseite) und 175 Seiten mit schwachem Inhalt (einzelne Zeile, heller Stempel, kleines Logo, dünne Linie, blasse Handschrift/Bleistift, Seitenzahl in Kopf-/Fußzeile, normale Textseiten). Sweep über Kontrast 12–100, Fleck 3–50, Rand 0–10 %.
- Ergebnis: Alter Vorgabewert (48/12/6 %) entfernte 58 von 175 Inhaltsseiten (u. a. jede Seitenzahl näher als etwa 18 mm am Rand, haarfeine und blasse Linien). Neuer Standard (24/8/3 %): 0 von 175 Inhaltsseiten entfernt, 39 von 96 Leerseiten übersehen (Extremfälle: Randschatten ab etwa 8 mm, Schräglage ab 2–3° mit dunklem Bett, Fasern, deutliches Durchscheinen, Rauschen ab Sigma 16, dicker Staub). Übliches Rauschen, Grauschleier, Salz und Pfeffer, JPEG-Artefakte und Papiertextur gelten als leer. Auch über den vollen Weg (Bild-PDF, PDFium-Rendern, `PdfiumBlattPruefer`) wurde nie Inhalt entfernt.
- Zielkonflikt: Höherer Kontrast, Fleck oder Rand erkennt mehr Leerseiten, entfernt aber zuerst schwachen echten Inhalt; es gilt „Inhalt behalten“.
- Offen: Gegenprobe mit echten Scans des Nutzers. Regressionstests mit prozedural erzeugten Bildern: `Leer/KalibrierungTests.cs`.
