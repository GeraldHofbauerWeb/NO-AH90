#!/usr/bin/env bash
# Installs the freshly built zip the way NOMM would: BepInEx/plugins/NO-AH90/
# with a meta.json, so NOMM lists it and can switch it on/off.
set -euo pipefail
cd "$(dirname "$0")/.."
GAME="${GAME:-/mnt/games/SteamLibrary/steamapps/common/Nuclear Option}"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/NOAH90.csproj)
zip="dist/NO-AH90-$version.zip"
[ -f "$zip" ] || { echo "$zip fehlt – erst scripts/build.sh" >&2; exit 1; }
game_version=$(cat lib/refs/GAME_VERSION 2>/dev/null || echo "")

# Wherever NOMM currently keeps it (enabled or disabled), replace it there.
target="$GAME/BepInEx/plugins/NO-AH90"
[ -d "$GAME/BepInEx/disabledPlugins/NO-AH90" ] && target="$GAME/BepInEx/disabledPlugins/NO-AH90"
rm -rf "$target" && mkdir -p "$target"
unzip -q "$zip" -d "$target"
scripts/meta-json.sh "$version" "$game_version" > "$target/meta.json"
echo "installiert: $target"
