# Arbeitsweise in diesem Projekt

## 1. Zuerst die Spezifikation lesen

- Die Spezifikation liegt im Ordner `spec/`.
- Lies immer zuerst `spec/index.md`. Lies danach nur die Themen-Dateien, die für die Aufgabe relevant sind.
- Wenn Code und Spezifikation sich widersprechen oder die Spezifikation etwas offenlässt, frage nach, statt anzunehmen.
- Ändert sich das Verhalten, passe die Spezifikation im selben Schritt an.

## 2. Aufbau der Spezifikation

- `spec/index.md` enthält:
  - allgemeine Angaben zum Projekt (Ziel, Technik, Konventionen, Begriffe)
  - eine Liste aller Themen-Dateien, jeweils mit **einem Satz**, worum es darin geht
- Pro Thema oder Modul gibt es genau eine eigene Datei, z. B. `spec/benutzerverwaltung.md`.
- Details gehören in die Themen-Dateien, nicht in die `index.md`.
- Eine neue Themen-Datei bekommt sofort ihren Eintrag mit einem Satz in der `index.md`.

Beispiel für die Liste in der `index.md`:

```markdown
## Themen
- [benutzerverwaltung.md](benutzerverwaltung.md): Anlegen, Bearbeiten und Rollen der Benutzer.
- [export.md](export.md): Export der Daten als CSV und PDF.
```

## 3. Vor jedem Schritt: progress.md anlegen

- Lege vor Beginn jeder Aufgabe im Projektstamm eine `progress.md` an.
- Sie enthält alle Arbeitspakete der Aufgabe als Checkliste:

```markdown
# Fortschritt: <Aufgabe>
- [ ] Arbeitspaket 1
- [ ] Arbeitspaket 2
- [ ] Arbeitspaket 3
```

- Arbeite die Pakete der Reihe nach ab.
- Hake jedes Paket direkt nach dem Abschluss ab (`- [x]`), bevor du das nächste beginnst.
- Kommt unterwegs ein Paket dazu, trage es in `progress.md` ein.

## 4. Abschluss

- Sind alle Arbeitspakete erledigt, gebaut und getestet, **lösche `progress.md`**.
- Eine vorhandene `progress.md` bedeutet unerledigte Arbeit: Lies sie zu Beginn einer Sitzung und mach dort weiter.
- Fasse am Ende kurz zusammen, was geändert wurde.

## 5. Vorgehen mit Agenten

- Soll etwas **geplant** werden, nutze den Agenten `planer`.
- Soll etwas **implementiert** werden, nutze den Agenten `software-developer`.
- Der Plan des `planer` bildet die Arbeitspakete in `progress.md`; der `software-developer` arbeitet sie ab.
- Die tests des `tester` müssen erfolgreich sein. Er erstellt diese nach dem planer und erweitert diese nach dem developer
Fenster Bedienelemente deren Platzierung und die GUI werden durch de agenten `designer` erstellt