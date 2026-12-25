#!/bin/sh
# Per-user installer for PDF ReArranger (no root needed).
# Run from the unpacked folder:  ./install.sh        (install)
#                                ./install.sh --uninstall
set -eu

HERE=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
DATA="${XDG_DATA_HOME:-$HOME/.local/share}"
APPDIR="$DATA/pdf-rearranger"
BINDIR="$HOME/.local/bin"
DESKTOPDIR="$DATA/applications"
ICONDIR="$DATA/icons/hicolor"

if [ "${1:-}" = "--uninstall" ]; then
    rm -rf "$APPDIR"
    rm -f "$BINDIR/PdfReArranger" "$DESKTOPDIR/pdf-rearranger.desktop" \
          "$ICONDIR/256x256/apps/pdf-rearranger.png" "$ICONDIR/scalable/apps/pdf-rearranger.svg"
    command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$DESKTOPDIR" || true
    echo "PDF ReArranger removed."
    exit 0
fi

[ -f "$HERE/PdfReArranger" ] || { echo "PdfReArranger binary not found next to install.sh" >&2; exit 1; }

mkdir -p "$APPDIR" "$BINDIR" "$DESKTOPDIR" "$ICONDIR/256x256/apps" "$ICONDIR/scalable/apps"
# Copy the program (everything except the installer and desktop/icon sources).
for f in "$HERE"/*; do
    case "$(basename "$f")" in
        install.sh|pdf-rearranger.desktop|pdf-rearranger.png|pdf-rearranger.svg) ;;
        *) cp -R "$f" "$APPDIR/" ;;
    esac
done
chmod +x "$APPDIR/PdfReArranger"
ln -sf "$APPDIR/PdfReArranger" "$BINDIR/PdfReArranger"

cp "$HERE/pdf-rearranger.png" "$ICONDIR/256x256/apps/pdf-rearranger.png"
cp "$HERE/pdf-rearranger.svg" "$ICONDIR/scalable/apps/pdf-rearranger.svg"
# Write the launcher with the absolute path to the installed binary.
sed "s|^Exec=.*|Exec=$APPDIR/PdfReArranger %f|" "$HERE/pdf-rearranger.desktop" > "$DESKTOPDIR/pdf-rearranger.desktop"

command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$DESKTOPDIR" || true
command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t "$ICONDIR" || true

echo "Installed to $APPDIR"
echo "Menu entry created; command line: PdfReArranger [file.pdf ...] (needs $BINDIR in PATH)"
