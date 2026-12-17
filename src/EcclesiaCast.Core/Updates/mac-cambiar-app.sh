#!/bin/sh
# The helper that puts the new EcclesiaCast.app in place of the old one once
# the program has closed (docs/plan-mac.md, section 10; batch 25). The program
# (MacUpdateInstaller) writes it to its update folder and starts it with
# /bin/sh just before it ends:
#
#   mac-cambiar-app.sh <pid> <new .app> <.app to replace> <reopen: 1|0> <log>
#
# The old .app is not touched until the new one is copied whole beside it, in
# the same folder, and its signature checked. Then two renames: the old one
# aside, the new one in its place. A power cut at any moment leaves a program
# that opens; whatever goes wrong puts the old one back. The lines it writes
# go to the program's log folder, in Spanish like the rest of the log.
PID="$1"
NEW="$2"
TARGET="$3"
REOPEN="$4"
LOG="$5"

exec >>"$LOG" 2>&1

say() {
  echo "$(date '+%Y-%m-%d %H:%M:%S') [ayudante] $*"
}

PARENT=$(dirname "$TARGET")
NAME=$(basename "$TARGET" .app)
INCOMING="$PARENT/.$NAME-nueva.app"
PREVIOUS="$PARENT/.$NAME-anterior.app"

give_up() {
  say "No se cambió el programa: $*"
  rm -rf "$INCOMING"
  if [ ! -d "$TARGET" ] && [ -d "$PREVIOUS" ]; then
    mv "$PREVIOUS" "$TARGET"
  fi
  if [ "$REOPEN" = 1 ] && [ -d "$TARGET" ]; then
    open "$TARGET"
  fi
  exit 1
}

say "Esperando que se cierre el programa (proceso $PID)"
waited=0
while kill -0 "$PID" 2>/dev/null; do
  waited=$((waited + 1))
  if [ "$waited" -gt 600 ]; then
    # Still open after two minutes: it is not this helper's to close it.
    REOPEN=0
    give_up "el programa no se cerró en dos minutos"
  fi
  sleep 0.2
done

[ -d "$NEW" ] || give_up "no está la versión nueva en $NEW"
[ -d "$TARGET" ] || give_up "no está el programa en $TARGET"

# What an earlier try may have left (never the only copy: TARGET is there).
rm -rf "$INCOMING" "$PREVIOUS"

say "Copiando la versión nueva al lado de $TARGET"
ditto "$NEW" "$INCOMING" || give_up "no se pudo copiar la versión nueva"
codesign --verify --deep --strict "$INCOMING" || give_up "la firma de la copia no es válida"
# Downloaded by the program itself it has no quarantine; just in case, so
# the Mac does not ask «Abrir igualmente» again.
xattr -dr com.apple.quarantine "$INCOMING" 2>/dev/null || true

# Opened again by hand while the copy was being made: a program in use is
# not moved from under it. The new version goes in next time. The path is
# compared as plain text (a search by pattern would read the dots and the
# parentheses as signs of the pattern, and a folder like
# «EcclesiaCast (1).app» would never match).
in_use() {
  ps -axww -o command= | (
    while IFS= read -r line; do
      case "$line" in "$TARGET"/Contents/MacOS/*) exit 0 ;; esac
    done
    exit 1
  )
}

if in_use; then
  REOPEN=0
  give_up "el programa se volvió a abrir mientras se preparaba el cambio"
fi

say "Cambiando el programa"
mv "$TARGET" "$PREVIOUS" || give_up "no se pudo apartar la versión anterior"
if ! mv "$INCOMING" "$TARGET"; then
  mv "$PREVIOUS" "$TARGET"
  give_up "no se pudo poner la versión nueva en su lugar"
fi

rm -rf "$PREVIOUS" || say "No se pudo borrar $PREVIOUS (quedó oculto; no molesta)"
# So the Finder and the Dock notice the new version at once.
touch "$TARGET"
say "Listo: $TARGET es la versión nueva"

if [ "$REOPEN" = 1 ]; then
  open "$TARGET"
fi
exit 0
