# Hauptansicht und Markieren

## Darstellung
- Die Hauptansicht zeigt alle geladenen Blätter als Vorschaubilder (Kacheln) in einem Raster, in Ladereihenfolge.
- Jede Kachel zeigt: Vorschau, Quelldatei und Seitennummer.
- Die Vorschaugröße ist einstellbar (Zoom): 25 % bis 300 %, Schrittweite 25 %, Standard 100 %. Die Einstellung wird gemerkt.
- Vorschauen werden mit der Bildschirmskalierung (HiDPI) gerendert: Pixelbreite = Kachelbreite × Skalierungsfaktor, höchstens 2400 px; die Kachelgröße bleibt unverändert. Ändert sich der Faktor (z. B. anderer Monitor), werden die Vorschauen neu gerendert.
- Gedrehte Blätter (aus der Sammelspalte) werden auch hier gedreht dargestellt.

## Markieren
- Klick auf ein Blatt markiert es, erneuter Klick hebt die Markierung auf.
- Jede Markierung erhält eine **laufende Nummer in Reihenfolge des Markierens** (1, 2, 3 …), sichtbar als Zahl auf der Kachel.
- Wird eine Markierung aufgehoben, rücken die übrigen Nummern nach.
- „Alle markieren“ markiert in der Reihenfolge der Hauptansicht; „Markierung aufheben“ löscht alle Markierungen.
- Die Markierungsnummer entspricht der Position beim Speichern; maßgeblich ist die Reihenfolge in der Sammelspalte (siehe [sammelspalte.md](sammelspalte.md), [speichern.md](speichern.md)).
- **Mehrfachauswahl** wie im Dateimanager: Shift+Klick markiert den Bereich vom zuletzt markierten Blatt (Anker) bis zum angeklickten, Strg+Klick markiert einzelne Blätter. Bereichsmarkierung nummeriert in Reihenfolge der Hauptansicht.
- Shift+Klick ist **nicht verfügbar** (ohne Wirkung), solange es keinen Anker gibt, also kein Blatt markiert ist oder das zuletzt markierte Blatt wieder entmarkiert wurde.

## Löschen
- **Entf-Taste:** löscht **alle markierten** Blätter.
- **Rechtsklick → „Entfernen“:** löscht **nur das angeklickte** Blatt, unabhängig von der Markierung.
- Gelöschte Blätter verschwinden aus Hauptansicht und Sammelspalte, ohne zu speichern. Die Nummern der übrigen Markierungen rücken nach.

## Bedienung und Rückmeldung
- Tastatur: Pfeiltasten bewegen den Fokus im Raster, Leertaste/Enter markiert, Shift+Pfeil erweitert den Bereich, Strg+A markiert alle, Entf löscht die markierten Blätter.
- Eine markierte Kachel ist erkennbar an Nummernplakette (oben links), dickerem Rahmen und leichtem Hintergrundton; Hover und Fokus sind sichtbar.
- Jede Kachel hat einen Tooltip mit vollem Dateinamen und einen Screenreader-Namen (z. B. „Blatt 3, Datei.pdf Seite 2, markiert als Nummer 1“).
- Shift+Klick ohne Anker bleibt ohne Wirkung auf die Markierung, zeigt aber in der Statuszeile den Hinweis „Zuerst ein Blatt markieren“.
- Entf löscht bei **5 oder mehr** markierten Blättern erst nach Rückfrage (kein Rückgängig vorhanden); Rechtsklick → „Entfernen“ löscht ohne Rückfrage und meldet „Blatt entfernt“ in der Statuszeile.
- Bei Zoom unter 50 % wird die Kachelbeschriftung ausgeblendet (Tooltip bleibt).
- Ohne Blätter zeigt die Hauptansicht einen Hinweis („Noch keine Blätter. PDF laden (Strg+O) oder hierher ziehen.“). Beim Ziehen von Dateien über das Fenster erscheint ein gestrichelter Rahmen „PDF-Dateien hier ablegen“.
- Statuszeile: Fehler mit Symbol und Text, rechts „N Blätter · M markiert“.
