# PDF Arranger

Desktop tool (C# / Avalonia) inspired by "PDF Arranger": load PDF files, mark pages, arrange and rotate them, and save them as a new PDF.

> **Status:** specification phase – there is no code yet. The work packages for the implementation are listed in [progress.md](progress.md).

## Features (planned)

- **Load PDFs** via menu or drag & drop, at any time; newly loaded pages are appended at the end.
- **Blank pages** (including scans that contain only noise) are removed automatically on load.
- **Marking** pages with a running number; Shift+click for ranges, Ctrl+click for single pages.
- **Collection column** on the right holding all pages: reorder by drag & drop, rotate by 90°, delete.
- **Saving** the marked pages in the order of the collection column; optionally the saved pages are removed from the overall selection afterwards.
- Form fields are preserved; metadata is only carried over if all sources agree.

## Specification

The full specification (written in German) is in the [spec/](spec/) folder; start with [spec/index.md](spec/index.md).

| File | Content |
|---|---|
| [index.md](spec/index.md) | Goal, technology, conventions, terms |
| [laden.md](spec/laden.md) | Loading via menu and drag & drop, removing blank pages |
| [hauptansicht.md](spec/hauptansicht.md) | Tiles, marking, deleting |
| [sammelspalte.md](spec/sammelspalte.md) | Right-hand column, order, rotating |
| [speichern.md](spec/speichern.md) | Saving, "remove from overall selection" option, metadata |

## Workflow

See [.claude/CLAUDE.md](.claude/CLAUDE.md): specification first, work packages tracked in `progress.md`, implemented package by package.
