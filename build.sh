#!/bin/bash
# Compila SpireLegacy.dll. Precisa do .NET SDK e das DLLs do jogo.
# Uso: GAME="/caminho/para/Slay the Spire 2" ./build.sh
set -e
shopt -s nullglob
cd "$(dirname "$0")"
GAME="${GAME:-/mnt/user-data/uploads/Slay the Spire 2}"
LIBS="$GAME/data_sts2_windows_x86_64"
[ -d "$LIBS" ] || { echo "Pasta do jogo nao encontrada: $LIBS"; exit 1; }
CSC=$(find "${DOTNET_ROOT:-/usr/lib/dotnet}" -name csc.dll | head -1)
[ -n "$CSC" ] || { echo "Compilador csc.dll nao encontrado. Defina DOTNET_ROOT."; exit 1; }
R=(); for f in "$LIBS"/*.dll; do R+=("-r:$f"); done
A=(); for f in art/*.png art/*.pcm art/*.webp; do A+=("-resource:$f,$(basename "$f")"); done
dotnet exec "$CSC" -nologo -noconfig -nostdlib -optimize+ -deterministic -t:library -langversion:latest -out:SpireLegacy.dll "${R[@]}" "${A[@]}" *.cs
