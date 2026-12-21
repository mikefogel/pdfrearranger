# PDF ReArranger – Spezifikation

## Ziel
Ein Desktop-Werkzeug (PDF ReArranger, eigenständig und nicht mit dem Original verbunden) nach dem Vorbild von „PDF Arranger“: PDF-Dateien werden geladen, alle Seiten („Blätter“) erscheinen als Vorschau. Blätter werden markiert, in einer Sammelspalte angeordnet/gedreht und als neue PDF-Datei gespeichert.

## Technik
- Desktop-Anwendung, C# / Avalonia UI (laut Agent `software-developer`). (bestätigt)
- Zielplattformen: **Windows und Linux (Fedora)**. Der Code ist plattformunabhängig (keine Windows-spezifischen APIs, Pfade über `Path`, Einstellungen im jeweils üblichen Benutzerordner, z. B. `%APPDATA%` bzw. `~/.config`). Die PDF-Bibliothek muss native Binärdateien für Windows (x64) und Linux (x64) liefern. Linux-Auslieferung: eigenständig veröffentlichte Version (`dotnet publish`, linux-x64), optional als Paket für Fedora (RPM/Flatpak) – offen.
- PDF-Bibliothek: PDFium-basiert (z. B. PDFiumCore) zum Lesen, Rendern und Übernehmen von Seiten samt Formularfeldern. Ob Formularfelder dabei vollständig erhalten bleiben, wird früh mit einem Test (AP10) geprüft; bei Bedarf wird für das Schreiben eine andere Bibliothek mit passender Lizenz gewählt und hier vermerkt.
- Gewählte PDF-Bibliothek (Lesen/Rendern): **PDFiumCore 4688.0.0** (NuGet, Wrapper um PDFium, Lizenz **Apache-2.0**; PDFium selbst BSD-3/Apache-2.0 – mit öffentlichem Open-Source-Repo vereinbar). Liefert native Binärdateien für win-x64 und linux-x64 (außerdem win-x86, osx-x64) mit. Umsetzung im Projekt `PdfArranger.Pdf` (`PdfiumLesedienst`); Core bleibt frei von PDF-Bibliotheken. PDFium ist nicht thread-sicher, Zugriffe werden serialisiert. Für das Schreiben siehe nächster Punkt.
- Gewählte PDF-Bibliothek (Schreiben): **PDFsharp 6.2.4** (NuGet, Lizenz **MIT**, reines .NET, läuft auf Windows und Linux; `PdfSharpSchreibdienst`). Begründung (Spike AP10): PDFium (`FPDF_ImportPagesByIndex`) übernimmt zwar die Widget-Annotationen, legt aber kein `/AcroForm` (Feldliste, Standard-Darstellung, Ressourcen) an, die Felder sind dadurch in Viewern nicht zuverlässig bedienbar; außerdem bietet PDFium keine Schreib-API für Dokument-Metadaten. PDFsharp importiert Seiten samt Annotationen; das `/AcroForm` wird beim Speichern aus den Widgets der übernommenen Seiten neu aufgebaut (Feldliste, `/DA`, `/DR`, `/NeedAppearances` aus der ersten Quelle mit Formular). Bekannte Grenzen: gleichnamige Felder aus verschiedenen Quellen werden nicht umbenannt oder zusammengeführt; hierarchische Felder (Parent/Kids) können ungenutzte Seiten der Quelle mitziehen; Links/Sprungziele auf nicht übernommene Seiten können diese Seiten mitimportieren; JavaScript-Berechnungsreihenfolge (`/CO`) und Signaturen werden nicht übernommen; verschlüsselte Quellen werden als passwortgeschützt gemeldet. PDFsharp setzt den Produzenten beim Speichern selbst; der Eintrag wird längenerhaltend auf „PDF ReArranger“ korrigiert (`ProduzentKorrektur`). Geschrieben wird atomar über eine temporäre Datei im Zielordner.

## Konventionen
- Sprache der Oberfläche und der Spezifikation: Deutsch.
- Originaldateien werden nie verändert; gespeichert wird immer in eine neue Datei.
- Jede Verhaltensänderung wird im selben Schritt in der Spezifikation nachgezogen.

## Begriffe
- **Blatt**: eine einzelne Seite aus einer geladenen PDF-Datei.
- **Hauptansicht**: Bereich mit allen geladenen Blättern (Gesamtauswahl).
- **Markierung**: Blatt ist für das Speichern ausgewählt und trägt eine Nummer (Position beim Speichern).
- **Sammelspalte**: Spalte an der rechten Seite, die alle Blätter aufnimmt und deren Reihenfolge/Drehung bestimmt.
- **Leeres Blatt**: Blatt ohne sichtbaren Inhalt (siehe [laden.md](laden.md)).

## Themen
- [laden.md](laden.md): Laden von PDF-Dateien per Menü und Drag & Drop, auch fortlaufend, inkl. Entfernen leerer Blätter.
- [hauptansicht.md](hauptansicht.md): Darstellung der Blätter, Markieren (auch Bereich/Mehrfach) und Löschen.
- [sammelspalte.md](sammelspalte.md): Rechte Spalte mit allen Blättern, maßgebliche Reihenfolge, Umsortieren per Drag & Drop und Drehen.
- [speichern.md](speichern.md): Speichern der markierten Blätter in Spaltenreihenfolge, optional Entfernen aus der Gesamtauswahl.

## Offene Fragen
Siehe die jeweiligen Themen-Dateien (Abschnitt „Offen“).

## Oberfläche (allgemein)
- Hell- und Dunkelmodus: Farben, Abstände und Schriftgrößen kommen aus zentralen Ressourcen, nicht fest im XAML.
- Markierungen und Zustände werden nie nur über Farbe gezeigt (zusätzlich Rahmenstärke, Symbol, Text).
- Tastaturbedienung und Screenreader-Namen für alle Bedienelemente.
- Mindestfenstergröße 720 × 480; Startgröße 1132 × 700.
- Dialoge: „Abbrechen“ steht links von der bestätigenden Schaltfläche; die bestätigende Schaltfläche ist als Hauptaktion hervorgehoben.
- Touch wird vorbereitet: Zielgrößen für Schaltflächen mindestens 44 dp, Zoom zusätzlich über Plus-/Minus-Schaltflächen.
