#!/bin/bash
# Checks every place that lists the map ids against the maps the game has (MapLayoutCatalog.asset, written by the
# builder), in this repo and, when they're checked out next to it, the backend and the backoffice.
#   bash .claude/skills/new-map/scripts/maps_check.sh
# Exit code 1 if a list misses a map. Run it after build_map, before the PR.

cd "$(cd "$(dirname "${BASH_SOURCE[0]}")" && git rev-parse --show-toplevel)" || exit 2
CATALOG=Assets/_Project/Scenes/MapLayoutCatalog.asset
NAMES=$(grep -oE 'sceneName: Map_[A-Za-z]+' "$CATALOG" | sed 's/sceneName: Map_//')
[ -n "$NAMES" ] || { echo "no maps found in $CATALOG"; exit 2; }
echo "$(echo "$NAMES" | wc -l | tr -d ' ') maps in the catalog: $(echo "$NAMES" | tr 'A-Z' 'a-z' | tr '\n' ' ')"

missing_total=0
# check <file> <how>: how = id (the lowercase id as a word), tick (`id`), quoted ('id' or "id"), scene (Map_Name), bold (**Name**)
check() {
  local file="$1"; shift
  [ -f "$file" ] || { printf 'skipped  %s (not checked out)\n' "$file"; return; }
  local miss="" name id how found
  for name in $NAMES; do
    id=$(echo "$name" | tr 'A-Z' 'a-z')
    for how in "$@"; do
      case "$how" in
        id) found=$(grep -cE "(^|[^a-z_])$id([^a-z_]|$)" "$file") ;;
        tick) found=$(grep -cF "\`$id\`" "$file") ;;
        quoted) found=$(grep -cE "[\"']$id[\"']" "$file") ;;
        scene) found=$(grep -cF "Map_$name" "$file") ;;
        bold) found=$(grep -cF "**$name**" "$file") ;;
      esac
      [ "${found:-0}" -gt 0 ] || miss="$miss $id ($how)"
    done
  done
  if [ -z "$miss" ]; then printf 'ok       %s\n' "$file"; else printf 'MISSING  %s:%s\n' "$file" "$miss"; missing_total=1; fi
}

check Assets/_Project/Scripts/Net/NetLobby.cs quoted
check Assets/_Project/Scripts/Net/GameServer.cs id
check docker-compose.yml id
check README.md tick scene bold
check .claude/skills/unity-playtest/SKILL.md scene
check .claude/skills/unity-playtest/scripts/unity.sh id
check .claude/skills/game-server-deploy/SKILL.md tick
check .claude/skills/game-server-deploy/scripts/server.sh id
check ../moba-arpg-backoffice/src/pages/Matches.tsx quoted
check ../moba-arpg-backend/src/Moba.Api/Data/Entities.cs quoted
exit $missing_total
