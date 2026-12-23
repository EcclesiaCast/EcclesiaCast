#!/bin/bash
# Builds "EcclesiaCast.app" from a self-contained osx-arm64 publish, signs it
# locally (no Apple account: ad-hoc signature, docs/plan-mac.md section 9) and
# leaves the two files a release carries (section 8):
#
#   EcclesiaCast-<version>-mac-chip-apple.dmg  the window to drag the program
#                                              to Applications (the download)
#   EcclesiaCast-<version>-mac-chip-apple.zip  the same .app, for the update
#                                              from inside the program
#
# Both keep the execute permissions and the signatures (ditto, hdiutil).
# Started in the prototype of batch 1; the icon, the licenses and the .dmg
# came in batch 24.
#
#   src/EcclesiaCast.Desktop/mac/bundle.sh <publish folder> <output folder> <version>
set -euo pipefail

PUBLISH="$1"
OUT="$2"
VERSION="${3:-0.0.0}"
HERE="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$HERE/../../.." && pwd)"
APP="$OUT/EcclesiaCast.app"
NAME="EcclesiaCast-${VERSION}-mac-chip-apple"
ZIP="$OUT/$NAME.zip"
DMG="$OUT/$NAME.dmg"
EXE="EcclesiaCast.Desktop"

rm -rf "$APP" "$ZIP" "$DMG"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

# The program and everything .NET publishes go next to the executable.
cp -R "$PUBLISH/." "$APP/Contents/MacOS/"

# The Bibles and the sample backgrounds are data, not code: they go to
# Resources (MacPlatformPaths.BundledFolder looks there).
mv "$APP/Contents/MacOS/bibles" "$APP/Contents/Resources/bibles"
mv "$APP/Contents/MacOS/fondos" "$APP/Contents/Resources/fondos"

# The version of the program, for Finder's «Obtener información». macOS
# wants only numbers and dots there: «1.4.0-mac.12» goes as «1.4.0».
PLAIN="${VERSION%%-*}"
sed -e "s|<string>0.0</string>|<string>${PLAIN}</string>|" \
    -e "s|<string>0.0.0</string>|<string>${PLAIN}</string>|" \
    "$HERE/Info.plist" > "$APP/Contents/Info.plist"
plutil -lint "$APP/Contents/Info.plist"
chmod +x "$APP/Contents/MacOS/$EXE"

# The icon Finder and the Dock show (Info.plist names it), made by
# installer/make-icns.ps1 from the same artwork as the Windows .ico.
cp "$HERE/EcclesiaCast.icns" "$APP/Contents/Resources/EcclesiaCast.icns"

# The licenses: the program's own (GPL-3.0), the list of everything that goes
# inside (THIRD-PARTY-NOTICES.md) with Apache's text, and LibVLC's, with where
# its source is (docs/plan-mac.md section 14). Also the notices of what Skia,
# HarfBuzz and the .NET runtime carry inside (libpng, FreeType, zlib...), as
# their packages publish them: those licenses ask for them next to the binary.
# The Bibles and the backgrounds carry theirs in their own folders.
mkdir -p "$APP/Contents/Resources/licencias"
cp "$REPO/LICENSE" "$APP/Contents/Resources/licencias/EcclesiaCast-GPL-3.0.txt"
cp "$REPO/THIRD-PARTY-NOTICES.md" "$APP/Contents/Resources/licencias/"
cp "$HERE/licencias/LibVLC.md" "$HERE/licencias/LGPL-2.1.txt" "$HERE/licencias/GPL-2.0.txt" \
   "$HERE/licencias/Apache-2.0.txt" "$HERE/licencias/SkiaSharp-HarfBuzz-avisos.txt" \
   "$HERE/licencias/dotnet-avisos.txt" "$HERE/licencias/Ortografia.md" \
   "$HERE/licencias/Hunspell.txt" "$APP/Contents/Resources/licencias/"

# LibVLC goes inside: VideoLAN.LibVLC.Mac leaves only the Apple-chip build in
# an osx-arm64 publish, with its plugins. Without them no video plays, so a
# bundle missing any of it is not packed.
VLC="$APP/Contents/MacOS/libvlc/osx-arm64/lib"
echo "== Arquitectura de las piezas nativas"
file "$APP/Contents/MacOS/$EXE"
file "$VLC/libvlc.dylib"
file "$VLC/libvlccore.dylib"
if [ -d "$APP/Contents/MacOS/libvlc/osx-x64" ]; then
  echo "ERROR: se coló la versión Intel de LibVLC" >&2
  exit 1
fi
plugins=$(find "$VLC/vlc/plugins" -name '*.dylib' 2>/dev/null | wc -l | tr -d ' ')
echo "Complementos de VLC: $plugins"
if [ "$plugins" -lt 50 ]; then
  echo "ERROR: faltan los complementos de VLC en $VLC/vlc/plugins" >&2
  exit 1
fi

echo "== Lo que viene con el programa"
ls "$APP/Contents/Resources/bibles" "$APP/Contents/Resources/fondos" "$APP/Contents/Resources/licencias"
ls "$APP/Contents/MacOS/Assets/Fonts" 2>/dev/null || true

# Inside out: every Mach-O file first (dylibs, VLC plugins, createdump),
# then the whole bundle. On an Apple chip nothing runs without a signature.
echo "== Firmando las piezas nativas"
count=0
while IFS= read -r -d '' f; do
  if file -b "$f" | grep -q 'Mach-O'; then
    # Some files of .NET come signed by Microsoft with a date codesign does not
    # accept («timestamps differ by 182 seconds», libclrgc.dylib, 19/12/2026):
    # there the old signature goes first.
    if ! codesign --force --timestamp=none --sign - "$f"; then
      codesign --remove-signature "$f"
      codesign --force --timestamp=none --sign - "$f"
    fi
    count=$((count + 1))
  fi
done < <(find "$APP/Contents/MacOS" -type f ! -name "$EXE" -print0)
echo "Firmadas: $count"

echo "== Firmando el paquete"
codesign --force --deep --timestamp=none --sign - "$APP"

codesign --verify --deep --strict --verbose=2 "$APP"

echo "== Comprimiendo (para la actualización)"
ditto -c -k --keepParent "$APP" "$ZIP"

# The .dmg: the program and a link to /Applications side by side, so it is
# dragged across as on any Mac. The link keeps the system folder's own name;
# no text of ours goes in the window. Compressed (UDZO), read only.
echo "== Armando el .dmg"
STAGE="$OUT/dmg"
rm -rf "$STAGE"
mkdir -p "$STAGE"
ditto "$APP" "$STAGE/EcclesiaCast.app"
ln -s /Applications "$STAGE/Applications"
# hdiutil sometimes finds the disk busy on GitHub's Macs: a few tries.
made=0
for try in 1 2 3 4 5; do
  if hdiutil create -volname "EcclesiaCast" -srcfolder "$STAGE" -fs HFS+ \
       -format UDZO -imagekey zlib-level=9 -ov "$DMG"; then
    made=1
    break
  fi
  echo "hdiutil falló (intento $try); de nuevo en 5 segundos"
  sleep 5
done
rm -rf "$STAGE"
if [ "$made" -ne 1 ]; then
  echo "ERROR: no se pudo armar el .dmg" >&2
  exit 1
fi
hdiutil verify "$DMG"

du -sh "$APP"
ls -lh "$ZIP" "$DMG"
