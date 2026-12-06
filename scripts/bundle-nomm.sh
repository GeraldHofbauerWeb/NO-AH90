#!/usr/bin/env bash
# Packs dist/NO-AH90-<version>-NOMM.zip for players who get the mod
# before it is in the NOMNOM registry: the NO-AH90 folder (DLL plus
# meta.json) to drag into the NOMM window, and a short German LIESMICH.txt.
# Deliberately no .nommpack: importing one disables every mod not in the pack.
# Needs build/NOAH90.dll first: scripts/build.sh
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f build/NOAH90.dll ] || { echo "build/NOAH90.dll fehlt – erst scripts/build.sh" >&2; exit 1; }
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/NOAH90.csproj)
game_version=$(cat lib/refs/GAME_VERSION 2>/dev/null || echo "")

stage=$(mktemp -d)
trap 'rm -rf "$stage"' EXIT
mkdir -p "$stage/NO-AH90"
cp build/NOAH90.dll "$stage/NO-AH90/"
scripts/meta-json.sh "$version" "$game_version" > "$stage/NO-AH90/meta.json"
# CRLF, so Notepad on Windows shows the lines.
sed 's/$/\r/' > "$stage/LIESMICH.txt" <<TXT
NO-AH90 $version (Testversion für Nuclear Option $game_version)

Fügt den AH-90 Imp hinzu, einen eigenen Kampfhubschrauber auf Basis des
UH-90 Ibis. Er steht in jedem Hangar, der den UH-90 anbietet, und lässt
sich für 40m kaufen (Rang 3). Der normale UH-90 bleibt unverändert.

Multiplayer: Alle Spieler einer Sitzung brauchen denselben Mod-Stand
(dieselbe Version von NO-AH90 und dieselben anderen Flugzeug- und
Waffen-Mods). Der Mod hängt dafür seine Kennung an die Spielversion. Die
Lobby-Liste zeigt dir deshalb nur Lobbys mit genau denselben Mods, und
der Beitritt in eine andere endet mit "Incorrect version". Für öffentliche
Lobbys ohne den Mod: NO-AH90 in NOMM ausschalten.
Ein Dedicated Server braucht den Mod in derselben Version.

Installation mit NOMM:
  1. Zip entpacken.
  2. Den Ordner "NO-AH90" ins NOMM-Fenster ziehen. NOMM legt ihn
     nach BepInEx/plugins/ und zeigt ihn als lokalen Mod an.
  BepInEx muss in NOMM eingeschaltet sein.

Ohne NOMM: den Ordner "NO-AH90" nach "Nuclear Option/BepInEx/plugins/"
kopieren.

Wenn etwas nicht stimmt: im Spiel mit F1 bei NO-AH90 "DebugDump"
einschalten (oder in "BepInEx/config/xyz.geraldhofbauer.noah90.cfg"
DebugDump = true setzen), das Spiel neu starten und danach
"BepInEx/LogOutput.log" an Gerry schicken.
TXT

out="$PWD/dist/NO-AH90-$version-NOMM.zip"
mkdir -p dist && rm -f "$out"
(cd "$stage" && zip -qr "$out" NO-AH90 LIESMICH.txt)
echo "dist/NO-AH90-$version-NOMM.zip"
