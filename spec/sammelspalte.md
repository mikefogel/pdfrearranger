# Sammelspalte (rechte Leiste)

## Aufbau
- Eine Spalte an der rechten Seite nimmt **alle** geladenen Blätter untereinander auf (verkleinerte Vorschau, scrollbar).
- Neu geladene Blätter erscheinen am Ende der Spalte.
- Markierte Blätter sind in der Spalte erkennbar (inkl. Markierungsnummer).

## Reihenfolge ändern
- Blätter lassen sich per Drag & Drop innerhalb der Spalte verschieben; eine Einfügemarke zeigt die Zielposition.
- **Nur die Reihenfolge in der Sammelspalte zählt** für das Speichern: Die markierten Blätter werden in der Reihenfolge gespeichert, in der sie in der Spalte stehen. Ohne Umsortieren entspricht das der Markierungsreihenfolge.

## Drehen
- Pro Blatt: 90° links, 90° rechts (Schaltflächen am Blatt oder Kontextmenü); zusätzlich im Menü „Bearbeiten → Markierte drehen“ für alle markierten Blätter.
- Die Drehung wird in Spalte und Hauptansicht angezeigt und beim Speichern übernommen.
- Das Original wird nicht verändert; die Drehung wird beim Speichern **zu einer bereits in der Quelle gesetzten Seitendrehung addiert**.

## Löschen
- Gleiche Regeln wie in der Hauptansicht (siehe [hauptansicht.md](hauptansicht.md)): Entf löscht alle markierten Blätter, Rechtsklick → „Entfernen“ nur das angeklickte.

## Markieren und Spaltenreihenfolge
- Beim Markieren wandert das Blatt in der Spalte **ans Ende des markierten Blocks** (die markierten Blätter bilden oben einen zusammenhängenden Block in Markierungsreihenfolge).
- Wird die Markierung aufgehoben, geht das Blatt an seine ursprüngliche Position (Ladereihenfolge) unter den unmarkierten Blättern zurück.
- Manuelles Umsortieren per Drag & Drop überschreibt diese Reihenfolge; die Markierungsnummern folgen der Spaltenreihenfolge.

## Aufbau und Bedienung (Oberfläche)
- Startbreite **320 px** (Mindestbreite 240 px, per Trenner einstellbar, Breite wird gemerkt).
- Kopf: Titel „Sammelspalte“ und Zähler „M von N markiert“.
- Zeilen: Miniatur (Seitenverhältnis erhalten, Drehung sichtbar), Nummernplakette, Dateiname und „S. n“, Drehschaltflächen links/rechts; Zeilenhöhe mindestens 72 dp.
- Markierter Block oben ist durch Abschnittsköpfe „Zum Speichern“ und „Weitere Blätter“ getrennt; Köpfe erscheinen nur, wenn die markierten Blätter einen Block am Anfang bilden UND unmarkierte folgen.
- Ziehgriff links; die Einfügemarke ist eine Linie in Akzentfarbe. Tastaturalternative: Alt+Pfeil hoch/runter verschiebt das fokussierte Blatt.
- Unten steht die Hauptschaltfläche **„Speichern…“** (volle Breite), die dasselbe tut wie Menü „Datei → Markierte Blätter speichern…“; ohne Markierung deaktiviert mit Tooltip „Zuerst Blätter markieren“.
- Ohne Blätter: Hinweis „Noch keine Blätter. PDF laden oder hierher ziehen.“
