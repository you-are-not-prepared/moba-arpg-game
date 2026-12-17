#!/bin/bash
# Build the Linux game server from the open Editor and (re)start it in Docker.
#   source .claude/skills/game-server-deploy/scripts/server.sh
# Needs the unity-playtest helpers (sourced below).

source "$(dirname "${BASH_SOURCE[0]}")/../../unity-playtest/scripts/unity.sh" || return 1

# Builds the server and waits for the builder's result line. The build runs on the Editor's main thread: the `ev`
# call itself times out after 5 s, but the build carries on. (Queueing it with delayCall is unreliable: when the
# Editor idles in the background, queued work may never run.)
# Success = the "Server built to ..." line AND some file in Builds/LinuxServer newer than the start. Don't judge by
# the code library alone: a build after a scene or prefab change rewrites the data files but can leave
# Assembly-CSharp.dll as it was.
build_server() {
  local marker="${TMPDIR:-/tmp}/moba-server-build-start" line=""
  touch "$marker"; sleep 1
  clearconsole
  ev 'Moba.EditorTools.GameBuilder.BuildLinuxServer(out string m); UnityEngine.Debug.Log(m); return m;' >/dev/null
  for i in $(seq 1 72); do
    # The result line, or the builder's answer when the Linux module isn't installed (no build happens then).
    line=$(unity command console --no-banner 2>&1 | grep -oE "Server (built|build)[^\"]{0,120}|Install 'Linux Dedicated Server Build Support'[^\"]{0,80}" | tail -1)
    [ -n "$line" ] && break
    sleep 5
  done
  sleep 3
  echo "${line:-no result line in the console after 6 min}"
  case "$line" in
    "Server built"*) ;;
    *) echo "BUILD FAILED OR DIDN'T RUN: check errors"; return 1 ;;
  esac
  [ -n "$(find Builds/LinuxServer -type f -newer "$marker" -print -quit 2>/dev/null)" ] \
    || { echo "BUILD OUTPUT UNCHANGED: nothing in Builds/LinuxServer is new"; return 1; }
  # Must be back on Windows/Player, or the Editor compiles as a dedicated server (UNITY_SERVER).
  ev 'return "editor target: " + UnityEditor.EditorUserBuildSettings.activeBuildTarget + "/" + UnityEditor.EditorUserBuildSettings.standaloneBuildSubtarget + ", http: " + UnityEditor.PlayerSettings.insecureHttpOption;'
  revert_noise
}

# (Re)starts the container with the current build and waits until it's ready for players. Extra args are extra compose
# files, e.g.:  deploy "$(nobots_override)"
deploy() {
  local files=(-f docker-compose.yml)
  for f in "$@"; do files+=(-f "$f"); done
  docker compose "${files[@]}" up -d --build 2>&1 | tail -1
  for i in $(seq 1 20); do
    sleep 2
    docker compose logs --tail 30 game-server 2>&1 | grep -q "Waiting for players" && break
  done
  server_log 4
}

# The game server's own log lines ([GameServer], [Matches]) plus real errors, without Unity's headless noise.
server_log() {
  docker compose logs --tail "${2:-400}" game-server 2>&1 | grep -E "\[GameServer\]|\[Matches\]|Exception|NullReference" \
    | grep -v "Built-in Resource" | tail -"${1:-15}"
}

# A compose override with no bots (bots with 1-gold test items end matches within a minute or two).
# Normal server again: deploy (with no override).
nobots_override() {
  local f="${TMPDIR:-/tmp}/moba-nobots.yml"
  printf 'services:\n  game-server:\n    environment:\n      MOBA_BOTS: "0"\n' > "$f"
  echo "$f"
}

# A compose override that runs one map (classic, zones, delve, breach, tidewater, skyreach, frontier, gloamwood, ironpass, clockwork), with $2 bots per team (default 1).
# Normal server again: deploy (with no override).
#   deploy "$(map_override tidewater)"
map_override() {
  local f="${TMPDIR:-/tmp}/moba-map-$1.yml"
  printf 'services:\n  game-server:\n    environment:\n      MOBA_MAP: "%s"\n      MOBA_BOTS: "%s"\n' "$1" "${2:-1}" > "$f"
  echo "$f"
}
