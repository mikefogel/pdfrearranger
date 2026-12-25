<p align="center">
  <img src="assets/icon-256.png" alt="PDF ReArranger icon" width="128" height="128">
</p>

<h1 align="center">PDF ReArranger</h1>

<p align="center">
  <a href="https://github.com/mikefogel/pdfrearranger/actions/workflows/ci.yml"><img src="https://github.com/mikefogel/pdfrearranger/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
</p>

A desktop tool for Windows and Linux (Fedora), written in C# with [Avalonia UI](https://avaloniaui.net/) and inspired by [PDF Arranger](https://github.com/pdfarranger/pdfarranger): load PDF files, see every page as a thumbnail, mark pages, arrange and rotate them, and save them as a new PDF.

PDF ReArranger is an independent project and is not affiliated with or endorsed by the original PDF Arranger.

> The user interface is currently in German. The specification in [spec/](spec/) is written in German as well.

![Main window, light theme](docs/screenshots/main-light.png)

![Main window, dark theme](docs/screenshots/main-dark.png)

## Features

- **Load PDFs** at any time via the menu (multi-select), by drag & drop, or by passing files on the command line. New pages are appended at the end; existing pages and marks stay untouched. The same file can be loaded more than once.
- **Blank pages are removed automatically** on load, including scans that contain only noise, a grey haze or scanner edges. The app reports how many pages were skipped. The detection is deliberately conservative: it must never discard a page with real content.
- **Marking** with running numbers: click to mark, click again to unmark, Shift+click for ranges, Ctrl+click for single pages, numbers close up when a mark is removed. Marks are shown by badge, border and tint, never by colour alone.
- **Collection column** on the right holds all pages: reorder them by drag & drop, rotate by 90° left or right, delete them. Only the order in this column counts when saving.
- **Saving** writes the marked pages in column order to a new file (the originals are never modified). An option "remove from overall selection" takes the saved pages out of the working set afterwards, which makes it easy to split a pile of scans into several documents.
- **Form fields are preserved.** Metadata (title, author, subject, keywords, creator) is carried over only if all source files agree; otherwise it is left empty.
- **Light and dark theme**, zoom of the thumbnails (25 % to 300 %), HiDPI-aware previews, full keyboard operation.
- **Windows and Linux** (win-x64 and linux-x64).

## Usage

1. Load PDFs (`Ctrl+O`, drag them onto the window, or start the program with file names).
2. Mark the pages you want to keep by clicking them. The number on a tile is the position in the result.
3. Optionally reorder or rotate pages in the collection column.
4. Press **Speichern…** (`Ctrl+S`) and choose a target file.

### Keyboard shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl+O` | Load PDF files |
| `Ctrl+S` | Save the marked pages |
| `Ctrl+A` | Mark all pages |
| `Ctrl+Shift+A` | Clear all marks |
| `Ctrl+L` / `Ctrl+R` | Rotate the marked pages left / right |
| `Delete` | Delete all marked pages (asks first for 5 or more pages) |
| Arrow keys, `Home`, `End` | Move the focus in the page grid |
| `Space` / `Enter` | Mark or unmark the focused page |
| `Shift` + arrow keys | Extend the marked range |
| `Alt` + `Up` / `Down` | Move the focused page in the collection column |

Mouse: click, `Shift`+click and `Ctrl`+click mark pages; right-click on a page offers "Entfernen" (deletes only that page); the zoom bar and the `+` / `-` buttons resize the thumbnails.

## Installation

**There is no published release yet.** Release packages are built by the GitHub Actions workflow [`release.yml`](.github/workflows/release.yml) when a tag matching `v*` is pushed. Once a release exists it will be available on the [Releases page](https://github.com/mikefogel/pdfrearranger/releases) as:

- `pdf-rearranger-win-x64.zip` (Windows)
- `pdf-rearranger-linux-x64.tar.gz` (Linux)

Both are self-contained (no .NET installation needed) and come with a `SHA256SUMS.txt`. The release packages themselves have **not been tested yet**.

### Verifying a download

Release packages are built only by the GitHub Actions pipeline and carry a [build provenance attestation](https://docs.github.com/en/actions/security-for-github-actions/using-artifact-attestations/using-artifact-attestations-to-establish-provenance-for-builds). It proves that a file was built from this repository by the `Release` workflow. Check a downloaded file with the [GitHub CLI](https://cli.github.com/):

```
gh attestation verify pdf-rearranger-win-x64.zip --repo mikefogel/pdfrearranger
```

The packages are **not code-signed** (no Windows Authenticode certificate), so Windows SmartScreen may warn about the unsigned executable.

### Linux notes

- Unpack the archive and run `./PdfReArranger/install.sh` for a per-user installation (no root needed): it copies the program to `~/.local/share/pdf-rearranger`, creates a menu entry with the correct `Exec=` path, installs the icon and links `PdfReArranger` into `~/.local/bin`. `./PdfReArranger/install.sh --uninstall` removes everything again.
- Without installing: `chmod +x PdfReArranger/PdfReArranger` and start `./PdfReArranger/PdfReArranger [file.pdf ...]`.
- The program has **not yet been tested on Fedora**; only the CI builds and tests on Ubuntu.

## Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
dotnet build
dotnet test
dotnet run --project src/PdfArranger.App
```

To open files directly: `dotnet run --project src/PdfArranger.App -- a.pdf b.pdf`.

## Project layout

| Project | Purpose |
|---|---|
| `src/PdfArranger.Core` | Model and services without UI or PDF library: pages, marking and column logic, load and save workflow, settings. |
| `src/PdfArranger.Pdf` | PDF access: reading and rendering with PDFium, blank-page detection, writing with PDFsharp. |
| `src/PdfArranger.App` | The Avalonia application: views, view models, styles and themes. |
| `src/PdfArranger.Tests` | xUnit tests for all of the above. |

## Libraries

| Library | Version | License |
|---|---|---|
| [Avalonia](https://avaloniaui.net/) (incl. Desktop, Fluent theme) | 11.2.3 | MIT |
| [PDFiumCore](https://github.com/Dtronix/PDFiumCore) (wrapper around PDFium) | 4688.0.0 | Apache-2.0 (PDFium: BSD-3-Clause / Apache-2.0) |
| [PDFsharp](https://github.com/empira/PDFsharp) | 6.2.4 | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | 8.3.2 | MIT |
| [Microsoft.Extensions.DependencyInjection](https://github.com/dotnet/runtime) | 8.0.1 | MIT |
| Tests: xunit, Microsoft.NET.Test.Sdk | 2.9.2 / 17.11.1 | Apache-2.0 / MIT |

## Project status

Early development; the core functions are implemented and covered by unit tests.

- Not yet tested on Fedora / real Linux desktops (drag & drop, file dialog and rendering still need a check).
- The blank-page threshold for noisy scans is still preliminary and will be calibrated with real scans.
- The release packages (Windows zip, Linux tar.gz) have not been tested yet.
- A final end-to-end acceptance with real documents is still open.

## Specification and progress

The behaviour is specified (in German) in [spec/](spec/), starting with [spec/index.md](spec/index.md). The open work packages are tracked in [progress.md](progress.md); the working rules are in [.claude/CLAUDE.md](.claude/CLAUDE.md).

## License

Released under the [MIT License](LICENSE). The libraries listed above keep their own licenses.
