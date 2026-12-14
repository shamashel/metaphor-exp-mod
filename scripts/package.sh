#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$ROOT/bin/Mods/Metaphor.DifficultyRewards"
DIST="$ROOT/dist"

cd "$ROOT"
export PATH="${DOTNET_ROOT:-$HOME/.dotnet}:$PATH"

VERSION="$(python3 - <<'PY'
import json
print(json.load(open("ModConfig.json"))["ModVersion"])
PY
)"

dotnet build -c Release

STAGE="$DIST/stage/Metaphor.DifficultyRewards"
rm -rf "$DIST/stage"
mkdir -p "$STAGE"

cp "$OUT/Metaphor.DifficultyRewards.dll" "$STAGE/"
cp "$OUT/ModConfig.json" "$STAGE/"
cp "$OUT/Preview.png" "$STAGE/"

ARCHIVE="$DIST/Metaphor.DifficultyRewards-${VERSION}.zip"
rm -f "$ARCHIVE" "$DIST"/*.7z
(
  cd "$DIST/stage"
  zip -r "$ARCHIVE" Metaphor.DifficultyRewards >/dev/null
)

echo "Packed $ARCHIVE"
ls -lh "$ARCHIVE"
