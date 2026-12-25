# Fortschritt: PDF ReArranger Umsetzung (C# / Avalonia)

## Stand (zuletzt geprüft nach Release v0.1.0)
Umgesetzt und committet: AP1–AP8, AP10–AP20, AP25–AP35. Release v0.1.0 (Pre-Release) ist veröffentlicht, Windows-Paket startet, Herkunftsnachweise geprüft, CI (Windows + Ubuntu) grün, 286 Tests.
**Offen, braucht den Nutzer** (deshalb bleibt diese Datei bestehen, siehe Regel „progress.md erst löschen, wenn alles erledigt“):
- AP9 Schwellenkalibrierung: echte Scans mit Rauschen vom Nutzer.
- AP21 Ende-zu-Ende-Abnahme mit echten PDFs (Markieren, Sammelspalte, Speichern, Dialoge wurden nie von Hand bedient).
- AP23/AP24 Fedora: Linux-Paket auf dem Fedora-Rechner testen; Paketform (RPM/Flatpak) entscheiden.
- AP22 Aufräumen: Rest nach AP21 (diese Datei löschen).

Schichten (lose gekoppelt, Abhängigkeit nur nach unten): Modell (reine Datentypen) <- Dienste (Interfaces + Implementierungen, ohne UI-Bezug) <- ViewModels <- Views (Avalonia). Zusammenbau per Dependency Injection. Zeiten sind Schätzungen (Spannen), Stand vor Beginn.
Spec-Quellen: spec/index.md, laden.md, hauptansicht.md, sammelspalte.md, speichern.md.

## Phase A – Fundament
- [x] AP1 Solution-Gerüst: Projekte Core (Modell+Dienste), App (Avalonia, ViewModels/Views), Tests; DI-Container; leeres Hauptfenster mit Menü „Datei“. Prüfung: baut, startet, Tests laufen. (45-90 Min)
- [x] AP2 Modell: Blatt (Quelldatei, Seitennummer, Drehung, Id), Sammlung/Sitzungszustand (Reihenfolge, Markierungen) als reine Klassen ohne UI/PDF-Bezug. Prüfung: Unit-Tests für Konstruktion/Gleichheit. (30-60 Min) – nach AP1
- [x] AP3 Dienst-Schnittstellen: IPdfLesedienst (Seitenzahl, Rendern), IPdfSchreibdienst, IDateiDialogDienst, IMeldungsDienst, IEinstellungenDienst; Fakes für Tests. Prüfung: kompiliert, Fakes nutzbar. (30-60 Min) – nach AP2

## Phase B – Zustandslogik (rein, ohne UI; parallel zu Phase C möglich)
- [x] AP4 Markierungslogik: Klick/erneuter Klick, laufende Nummern, Nachrücken, Alle markieren/aufheben, Shift-Bereich, Strg-Einzel. Prüfung: Unit-Tests je Regel aus hauptansicht.md. (60-120 Min) – nach AP2
- [x] AP5 Spaltenreihenfolge: Markieren schiebt Blatt hinter zuletzt markiertes, Aufheben zurück an Ladeposition unter Unmarkierte, manuelles Verschieben überschreibt, Nummern folgen Spaltenreihenfolge. Prüfung: Unit-Tests für alle drei Szenarien aus sammelspalte.md. (60-120 Min) – nach AP4
- [x] AP6 Drehen und Löschen im Zustand: 90° links/rechts (Modulo 360), Einzelblatt löschen (aus Hauptansicht und Spalte, Nummern rücken nach). Prüfung: Unit-Tests. (30-60 Min) – nach AP4, parallel zu AP5

## Phase C – PDF-Dienste (parallel zu Phase B möglich)
- [x] AP7 PDF-Lesedienst: PDF öffnen, Seitenzahl, Seite als Bitmap rendern (Vorschau und Erkennung); Fehler für defekt/passwortgeschützt als eigene Ausnahme mit Dateiname. Auswahl der PDF-Bibliothek vorab festlegen (siehe Rückfragen). Prüfung: Testdateien (normal, defekt, passwortgeschützt) liefern erwartete Ergebnisse. (60-120 Min) – nach AP3
- [x] AP8 Leer-Erkennung (eigener Dienst IBlattPruefer): Strukturprüfung (kein Text/keine Vektoren) plus Prüfung des gerenderten Bildes mit Toleranz; Schwelle konfigurierbar, Standard eher niedrig (nie echten Inhalt entfernen). Prüfung: Testsammlung (weiß, Rauschen, Grauschleier, Scanrand, Text, dünne Linie, kleines Logo): alle echten Inhalte werden behalten, Rauschen/weiß gilt als leer. (90-150 Min) – nach AP7
- [ ] AP9 Schwellenkalibrierung mit Beispielscans (spec „Offen“ in laden.md): Schwelle festlegen, Wert und Begründung in Kommentar/Testdaten dokumentieren. Prüfung: kein Blatt mit Inhalt der Beispielscans wird entfernt. Braucht Beispielscans vom Nutzer. (30-90 Min) – nach AP8
- [x] AP10 PDF-Schreibdienst: gewählte Blätter in gegebener Reihenfolge in neue Datei, Drehung als Seiten-Rotation, Formularfelder erhalten, Lesezeichen verwerfen, Metadaten-Regel (Titel, Autor, Betreff, Stichwörter, Ersteller: alle Quellen identisch = übernehmen, sonst leer; Datum/Produzent neu setzen), Drehung zur Quell-Rotation addieren; ZUERST Formularfeld-Test mit der PDFium-Bibliothek (Spike), Original unverändert, genau eine Ausgabedatei. Prüfung: Tests mit 2 Quellen (gleiche/verschiedene Metadaten, Formular, Drehung, Lesezeichen). (90-150 Min) – nach AP3

## Phase D – Anwendungsdienste
- [x] AP11 Ladedienst: mehrere Dateien laden, Blätter hinten anhängen, bestehender Zustand bleibt, gleiche Datei mehrfach erlaubt, Leerblätter überspringen und zählen, Fehler je Datei melden und weitermachen, Nicht-PDF ignorieren mit Meldung. Ergebnis: Anzahl übersprungener Blätter („3 leere Blätter übersprungen“). Prüfung: Tests mit Fakes (gemischte Dateien, Fehlerfall). (60-120 Min) – nach AP5, AP8
- [x] AP12 Speicherdienst-Ablauf: Markierte in Spaltenreihenfolge, nicht möglich ohne Markierung, Überschreib-Rückfrage, Option „aus Gesamtauswahl entfernen“ nur nach Erfolg, bei Fehler Zustand unverändert. Prüfung: Tests mit Fake-Schreibdienst (Erfolg/Fehler/Option an/aus). (45-90 Min) – nach AP6, AP10
- [x] AP13 Einstellungen: Standard „entfernen“ = an beim ersten Start, letzte Wahl und Vorschaugröße persistieren. Prüfung: Test Erststart und Neustart. (20-45 Min) – nach AP3

## Phase E – Oberfläche
- [x] AP14 Hauptfenster-Layout und ViewModels: Hauptansicht links, Sammelspalte rechts, Menü Datei („PDF laden…“, „Markierte Blätter speichern…“, deaktiviert ohne Markierung), Statuszeile für Meldungen. Prüfung: Fenster zeigt Layout, Menüzustände korrekt. (60-120 Min) – nach AP1, AP11-Schnittstelle
- [x] AP15 Hauptansicht-View: Kachelraster mit Vorschau (asynchron, gecacht), Quelldatei, Seitennummer, Markierungsnummer, Drehungsdarstellung, Zoom. Prüfung: Laden einer Test-PDF zeigt Kacheln; Zoom und Drehung sichtbar. (90-150 Min) – nach AP14, AP7
- [x] AP16 Markieren per UI: Klick, Shift+Klick, Strg+Klick, Alle markieren, Markierung aufheben, Entf löscht alle markierten, Rechtsklick „Entfernen“ nur das angeklickte; Shift+Klick ohne Anker wirkungslos. Prüfung: manuelle Checkliste gegen hauptansicht.md. (45-90 Min) – nach AP15, AP4, AP6
- [x] AP17 Sammelspalte-View: Vorschauliste, Markierungsnummer, Drehen-Schaltflächen und Kontextmenü, Löschen. Prüfung: Spalte spiegelt Hauptansicht, Drehung wirkt in beiden. (60-120 Min) – nach AP14, AP5, AP6
- [x] AP18 Drag & Drop in der Spalte: Umsortieren mit Einfügemarke, Zustandsänderung über AP5-Logik. Prüfung: Verschieben ändert Reihenfolge und Nummern; manuelle Prüfung. (60-120 Min) – nach AP17
- [x] AP19 Laden per UI: Dateidialog (Mehrfachauswahl) und Drop von Dateien ins Fenster, Meldungen (Nicht-PDF, Fehlerdatei, übersprungene Leerblätter), laufendes Nachladen. Prüfung: beide Wege laden, Nachladen hängt hinten an, Zustand bleibt. (60-120 Min) – nach AP14, AP11
- [x] AP20 Speichern per UI: Speichern-Dialog mit Kontrollkästchen (Standard an, gemerkt), Überschreib-Rückfrage, Fehlermeldung. Prüfung: Speichern mit Option an/aus verhält sich wie in speichern.md. (45-90 Min) – nach AP14, AP12, AP13

## Phase F – Abschluss
- [ ] AP21 Ende-zu-Ende-Abnahme: Durchlauf aller Spec-Abschnitte mit echten PDFs (inkl. Scans mit Rauschen, Formular-PDF, große Datei); Abweichungen als Pakete nachtragen; Spezifikation bei Verhaltensänderungen im selben Schritt anpassen. Prüfung: Checkliste je Spec-Satz abgehakt. (60-120 Min) – nach allen
- [ ] AP22 Aufräumen: README-Kurzhinweis zum Bauen, progress.md löschen (erst nach Freigabe, wenn alles gebaut und getestet). (15-30 Min) – nach AP21
  - Erledigt: README mit Bauanleitung (AP31); Repo geprüft: nur gewollte Dateien versioniert, keine bin/obj-Ordner, 0 Build-Warnungen; Test-Warnungen behoben (AP32); temporäre Testdateien im Scratchpad entfernt.
  - Offen: `progress.md` löschen, sobald AP9, AP21, AP23 und AP24 abgeschlossen sind und der Nutzer es freigibt.

## Phase G – Linux (Fedora)
- [ ] AP23 Plattformunabhängigkeit: keine Windows-spezifischen APIs, Pfade/Einstellungsordner plattformneutral, native PDF-Binärdateien für win-x64 und linux-x64. Prüfung: Build und Tests laufen unter Windows und Fedora. (60-120 Min) – laufend, spätestens nach AP7/AP13
  - Geprüft: Produktionscode ohne Windows-APIs (Suche nach DllImport/Registry/System.Windows/OperatingSystem leer); Einstellungen über `Environment.SpecialFolder.ApplicationData`; `libpdfium.so` und `pdfium.dll` liegen in den Paketen; Build und 286 Tests laufen auf Windows UND Ubuntu (CI) grün.
  - Offen: Lauf auf Fedora selbst (anderes Dateidialog-/Wayland-Verhalten, Schriften, Drag & Drop).
- [ ] AP24 Linux-Abnahme und Auslieferung: `dotnet publish -r linux-x64`, Start unter Fedora (Drag & Drop, Dateidialog, Rendering prüfen); Paketform (RPM/Flatpak) mit Nutzer klären. Prüfung: App läuft auf Fedora. (60-120 Min) – nach AP20
  - Erledigt: `pdf-rearranger-linux-x64.tar.gz` wird in der Pipeline gebaut und mit Herkunftsnachweis veröffentlicht (v0.1.0); Windows-Paket entpackt und gestartet (Fenster, Icon).
  - Offen: Start auf Fedora; Entscheidung RPM/Flatpak; `.desktop`-`Exec=`-Pfad im Paket.

## Zeit (Schätzung)
Summe aller Pakete grob 17-35 Std. Kritische Kette: AP1-AP2-AP4-AP5-AP11-AP14-AP15-AP17-AP18-AP21 etwa 11-22 Std. Parallel möglich: Phase B (AP4-AP6) mit Phase C (AP7-AP10); AP13 jederzeit nach AP3; AP19/AP20 nach AP14 parallel.

## Annahmen und Risiko
- Annahmen: PDF-Bibliothek mit Rendering und Seitenimport vorhanden, Beispielscans werden geliefert, Avalonia-Drag&Drop reicht ohne Zusatzbibliothek.
- Größtes Risiko: Formularfelder beim Seitenübernehmen erhalten (AP10) und die Rauschschwelle (AP8/AP9).

## Phase H – GUI-Überarbeitung (Designer-Review)
- [x] AP25 GUI-Grundlagen: Styles/Theme.axaml (Hell/Dunkel, Farben, Abstände 4/8/16/24, Schriften 12/14/20, Radien), Mindest-/Startgröße, Menü-Kürzel und Zugriffstasten, Splitter 8 px, Statuszeile (Symbol+Text, Zähler rechts, Live-Region), Zoom-Leiste (+/− 44 dp, Tooltip), Kachel-Feinschliff (Abstände, Beschriftung 12, Tooltip, Fokus/Hover, Vorschau-Platzhalter und Fehlerdarstellung, Plakette oben links, HighQuality-Interpolation), Dialoge (Abbrechen links, OK/Überschreiben hervorgehoben, Fokus, Beschriftungen), Leerzustand und Drop-Feedback in der Hauptansicht. Prüfung: App startet, Hell/Dunkel sichtbar korrekt, Tests grün. (120-240 Min) – vor AP16/AP17
- [x] AP26 DropPfade: file://-URIs mit Prozent-Kodierung (Linux/Wayland) verarbeiten, Test. (20-45 Min) – parallel zu AP25
- [x] AP27 Vorschauschärfe auf HiDPI: RenderScaling bei Zielbreite der Vorschau berücksichtigen. (30-60 Min) – nach AP25

- [x] AP28 Skalierung anbinden (Regression): `HauptansichtView.axaml.cs` liest `TopLevel.RenderScaling`, ruft `HauptansichtViewModel.SkalierungSetzen` auf (auch bei `ScalingChanged`, DataContext-Wechsel, Abmelden beim Verlassen des Visual Tree); ging bei AP16 verloren. Regressionstest soweit ohne UI möglich. (20-45 Min)

## Phase I – Icon, Kommandozeile, README
- [x] AP29 App-Icon: Entwurf als SVG (Quelle in `assets/`), daraus PNG-Größen und `.ico` (16–256 px); Fenster-Icon (Avalonia `Icon`), `ApplicationIcon` im App-Projekt (Windows-Exe), Linux: `.desktop`-Datei und PNG/SVG im Release-Paket (tar.gz), CI `release.yml` entsprechend ergänzen; Icon auch im README nutzbar. Prüfung: Fenster zeigt Icon, Exe hat Icon, Dateien im Paket. (60-120 Min)
- [x] AP30 Kommandozeile: als Argumente übergebene PDF-Dateien werden beim Start geladen (wie Menü/Drop; „Öffnen mit“, Skripte, Screenshots); Spezifikation in laden.md ergänzt. Prüfung: Test für Argument-Auswertung, Start mit Argument lädt Blätter. (30-60 Min)
- [x] AP31 README und Screenshots: README.md auf GitHub aktualisieren (Icon/Logo, Screenshots hell/dunkel mit geladenen Beispiel-PDFs, Funktionen, Bedienung/Tastenkürzel, Download/Release, Build aus Quellen für Windows und Fedora, Lizenzen der Bibliotheken, Projektstatus); Screenshots in `docs/` ohne simulierte Tastatur-/Mauseingaben (Start mit Kommandozeilen-Argument aus AP30, Fenster-Aufnahme). (60-120 Min) – nach AP29, AP30

## Phase J – Politur
- [x] AP32 Test-Warnungen xUnit1031 in HauptansichtViewModelTests beheben (async/await). (15-30 Min)
- [x] AP33 Abschnittskopf „Weitere Blätter“ nur zusammen mit „Zum Speichern“ anzeigen; Spec-Satz in sammelspalte.md. (15-30 Min)
- [x] AP34 Herkunftsnachweise (GitHub Artifact Attestations) in release.yml; README-Hinweis zur Prüfung mit `gh attestation verify`. (20-40 Min)

## Phase K – Umbenennung
- [x] AP35 Umbenennung in „PDF ReArranger“ (der Name „PDF Arranger“ gehört dem Original): Fenstertitel, Menü/Dialogtexte, README, spec/*.md, Icon-Beschreibungen, `.desktop` (Name/Exec/Icon-Dateinamen), Release-Artefakte (`pdf-rearranger-<rid>.zip/.tar.gz`), `AssemblyName` der Exe (`PdfReArranger`), Produzent-Metadatum der gespeicherten PDFs, CI-/Release-Texte; interne Namespaces/Projektnamen (`PdfArranger.*`) bleiben vorerst; Screenshots neu aufnehmen (Titelleiste). Prüfung: Build/Tests grün, App-Fenster heißt „PDF ReArranger“, keine Reste von „PDF-Arranger“/„PDF Arranger“ außer dem Hinweis auf das Original. (60-120 Min)

## Phase L – Selbstständiger Abschluss (Nutzer hat keine Beispielscans, testet später selbst)
- [x] AP9a Kalibrierung mit selbst erzeugten Scans: öffentliche/unkritische PDFs aus Downloads (Anleitungen, Datenblätter; keine privaten Dokumente) als Quelle, daraus künstliche Scans mit Rauschen, Grauschleier, Scanrand, Staub, Schräglage, JPEG; Parameter-Sweep; Standardwerte in `BlattPruefOptionen` nur ändern, wenn begründet; Regressionstests mit prozedural erzeugten Bildern; Spec laden.md „Offen“ aktualisieren. Nichts davon ins Repo außer Code/Tests/Spec. **Erledigt:** Standard jetzt Kontrast 24, Fleck 8, Rand 3 % (0 von 175 Inhaltsseiten entfernt, 39 von 96 Leerseiten übersehen), Build 0 Warnungen, 301 Tests grün; Gegenprobe mit Echtscans bleibt offen (AP9 selbst bleibt offen).
- [x] AP21a Automatisierte Ende-zu-Ende-Tests (Tester): Laden → Markieren → Spalte → Speichern mit echten PDFs/PDFium/PDFsharp, Formular, Drehung, Metadaten, große Datei; ohne Eingabesimulation. **Erledigt:** `src/PdfArranger.Tests/E2E` (61 Tests, 1 Skip mit Befund: Quelldatei als Ziel wird bei Bestätigung überschrieben, widerspricht „Quelldateien werden nie überschrieben“).

- [x] AP21b Quelldatei als Speicherziel ablehnen (Befund aus AP21a): `Speicherdienst` lehnt Ziel = Quelldatei eines geladenen Blatts (normalisiert, Windows ohne/Linux mit Groß-/Kleinschreibung) vor der Überschreib-Rückfrage mit Fehlermeldung ab; Spec speichern.md ergänzt; E2E-Skip entfernt, Unit-Tests ergänzt.
- [x] AP24a Linux-Installationsskript im Paket (`install.sh`: Ablage unter ~/.local, `.desktop` mit absolutem Exec, Symlink), release.yml und README anpassen; RPM/Flatpak bleibt Nutzerentscheidung. Erledigt: `packaging/linux/install.sh` (Rauchtest mit temporärem HOME: Installieren und Deinstallieren OK), release.yml und README angepasst; echter Test auf Fedora und RPM/Flatpak bleiben offen.
- [ ] Abschluss: Build, alle Tests, Statusbericht an den Nutzer. progress.md bleibt, weil Handtest (AP21), Fedora (AP23/24) und Echtscan-Gegenprobe (AP9) beim Nutzer liegen. Kein Commit ohne Auftrag.
