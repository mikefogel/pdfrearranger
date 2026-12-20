# Speichern

## Ablauf
- Menü „Datei → Markierte Blätter speichern…“ öffnet einen Speichern-Dialog (Zieldatei, PDF).
- Gespeichert werden alle **markierten** Blätter in der **Reihenfolge der Sammelspalte** (ohne Umsortieren = Reihenfolge des Markierens).
- Drehungen aus der Sammelspalte werden übernommen.
- Ohne Markierung ist Speichern nicht möglich (Menüpunkt deaktiviert).
- Vorhandene Zieldatei: Rückfrage vor dem Überschreiben. Die Quelldateien werden nie überschrieben.

## Option: Aus Gesamtauswahl entfernen
- Im Speichern-Dialog gibt es ein Kontrollkästchen „Gespeicherte Blätter aus der Gesamtauswahl entfernen“.
- Aktiv: Nach **erfolgreichem** Speichern verschwinden die gespeicherten Blätter aus Hauptansicht und Sammelspalte; die Markierungen sind damit aufgehoben.
- Inaktiv: Alle Blätter bleiben erhalten; die Markierungen werden beibehalten.
- Bei einem Fehler beim Speichern bleibt alles unverändert.
- Standardwert beim ersten Start: **an**. Die zuletzt gewählte Einstellung wird gemerkt.

## Metadaten und Formularfelder
- **Formularfelder** der gespeicherten Blätter bleiben erhalten.
- **Dokument-Metadaten** Titel, Autor, Betreff, Stichwörter, Ersteller: Ein Feld kann nur einen Inhalt haben. Haben die Quelldateien der gespeicherten Blätter für ein Feld **unterschiedliche** Werte, ist das ein Widerspruch und das Feld bleibt leer. Sind die Werte **identisch** (1:1), wird der Wert übernommen.
- **Technische Felder** werden nicht übernommen, sondern für die neue Datei gesetzt: Erstellungs- und Änderungsdatum = Zeitpunkt des Speicherns, Produzent = Name dieses Programms.
- **Lesezeichen** der Quelle werden verworfen.
- Pro Speichervorgang entsteht genau eine Ausgabedatei.
