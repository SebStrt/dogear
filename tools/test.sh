#!/bin/bash
# Usage, from the Dogear folder in Git Bash:  tools/test.sh <empty scratch folder>
# Builds, then runs the self-test parts side by side (about 90 s); the parts that read the screen wait, because "screen" and the notes of "paper", "stack", "boat" and "white" would cover what they look at. Safe while the real Dogear is running:
# it uses made-up data in the scratch folder. "screen" covers the right monitor and "logic" starts and closes charmap.
set -e; OUT="$1"; [ -n "$OUT" ] || { echo "give me a scratch folder"; exit 1; }
dotnet build -c Release -v q --nologo
X="${DOGEAR_EXE:-./bin/Release/net10.0-windows10.0.19041.0/Dogear.exe}"; mkdir -p "$OUT/shots"
for p in screen logic sound notion convert word calc shelf; do DOGEAR_DATA="$OUT/data-$p" timeout 60 "$X" --demo "$OUT/shots" $p & done; wait
for p in colours text; do DOGEAR_DATA="$OUT/data-$p" timeout 60 "$X" --demo "$OUT/shots" $p & done; wait
DOGEAR_DATA="$OUT/data-tack" timeout 60 "$X" --demo "$OUT/shots" tack      # alone: it compares pixels on the screen
for p in paper stack boat white; do DOGEAR_DATA="$OUT/data-$p" timeout 60 "$X" --demo "$OUT/shots" $p & done; wait
for p in result logic sound notion convert word calc shelf colours text tack paper stack boat white; do echo "== $p"; cat "$OUT/shots/$p.txt" || echo "FAIL  $p wrote no result"; done; cat "$OUT"/data-*/log.txt 2>/dev/null || true
echo "Pictures: $OUT/shots"
