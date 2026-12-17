#!/bin/bash
# Helpers for driving the open Unity Editor (moba-arpg-game) from Git Bash through the `unity` CLI.
#   source .claude/skills/unity-playtest/scripts/unity.sh
# Every function works from the moba-arpg-game folder (this script cd's there).

MOBA_TEST="$(cd "$(dirname "${BASH_SOURCE[0]}")" && git rev-parse --show-toplevel)"
cd "$MOBA_TEST" || return 1

# ---------- Running code in the Editor ----------

# Runs C# in the Editor and prints the returned value (or the error). The snippet must `return` something.
# The Editor's main thread gives up after ~5 s: queue long work (see game-server-deploy) instead.
ev() { unity command eval "$1" --result-only --no-banner 2>&1 | grep -oE '"result": ".*"|"message": ".*"' | head -3; }

# Prints just the returned value, unquoted (for use in variables).
evv() { ev "$1" | sed -E 's/^"(result|message)": "(.*)"$/\2/'; }

# Waits until the Editor finished compiling. $1 = C# bool expression that is true once the new code is in
# (e.g. 'System.Type.GetType("Moba.Net.NetItems, Assembly-CSharp") != null'); default: true.
compiled() {
  local expr="${1:-true}" r e
  for i in $(seq 1 60); do
    sleep 3
    r=$(ev "return \$\"{UnityEditor.EditorApplication.isCompiling}|{($expr)}\";")
    echo "$r" | grep -q 'False|True' && { echo "compiled"; return 0; }
    if [ $((i % 4)) -eq 0 ]; then
      e=$(unity command recompile_status --result-only --no-banner 2>&1 | grep -E 'error CS' | head -12)
      [ -n "$e" ] && { echo "$e"; return 1; }
    fi
  done
  echo "timeout: $r"; return 1
}

# Picks up changed scripts and waits for the compile. $1 as for compiled.
recompile() {
  ev 'UnityEditor.AssetDatabase.Refresh(); UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation(); return "refresh";' >/dev/null
  compiled "$1"
}

clearconsole() { unity command clear_console --no-banner >/dev/null 2>&1; }

# Console warnings and errors (logs left out), counted.
errors() {
  unity command console --no-banner 2>&1 | grep -oE '"(level|message)":"[^"]{0,250}' | paste - - \
    | grep -vi '"level":"log' | sort | uniq -c | head -${1:-15}
}

# ---------- Play mode ----------

openscene() { ev "UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"Assets/_Project/Scenes/${1:-Frontend}.unity\"); return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;"; }

# Enters play mode from a scene (default Frontend) with a clean console, and lets test input through.
play() {
  openscene "${1:-Frontend}" >/dev/null
  clearconsole
  unity command editor_play --no-banner >/dev/null 2>&1
  sleep 8
  testinput >/dev/null
}

# Leaves play mode and puts the Editor back the way the user expects it (Frontend open, normal input).
stop() {
  unity command editor_stop --no-banner >/dev/null 2>&1
  sleep 2
  restoreinput >/dev/null
  openscene Frontend
}

# Input reaches the game even when the Game view isn't focused (needed for key/uiclick from the shell).
testinput() { ev 'UnityEngine.Application.runInBackground = true; var s = UnityEngine.InputSystem.InputSystem.settings; s.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; s.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; return "test input on";'; }
restoreinput() { ev 'var s = UnityEngine.InputSystem.InputSystem.settings; s.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.PointersAndKeyboardsRespectGameViewFocus; s.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.ResetAndDisableNonBackgroundDevices; return "input restored";'; }

# ---------- The user's login (never print it, never log it out) ----------

# Moves the user's session token to a backup key so tests can't use their account.
token_aside() { ev 'var t = UnityEngine.PlayerPrefs.GetString("moba.auth.token", ""); if (t.Length > 0 && !UnityEngine.PlayerPrefs.HasKey("moba.auth.token.userbackup")) UnityEngine.PlayerPrefs.SetString("moba.auth.token.userbackup", t); UnityEngine.PlayerPrefs.DeleteKey("moba.auth.token"); UnityEngine.PlayerPrefs.Save(); return "token set aside (backup: " + UnityEngine.PlayerPrefs.HasKey("moba.auth.token.userbackup") + ")";'; }

# Puts the user's token back and removes the backup (also clears any test account's token).
token_restore() { ev 'var b = UnityEngine.PlayerPrefs.GetString("moba.auth.token.userbackup", ""); if (b.Length == 0) { UnityEngine.PlayerPrefs.DeleteKey("moba.auth.token"); UnityEngine.PlayerPrefs.Save(); return "no backup: test token cleared"; } UnityEngine.PlayerPrefs.SetString("moba.auth.token", b); UnityEngine.PlayerPrefs.DeleteKey("moba.auth.token.userbackup"); UnityEngine.PlayerPrefs.Save(); return "user token restored";'; }

# Logs the game in as a test account: token_use "$TOKEN" (from the backend's /auth/register or /auth/login).
# Call token_aside first; the Frontend reads the token when it starts, so call this before play.
token_use() { ev "UnityEngine.PlayerPrefs.SetString(\"moba.auth.token\", \"$1\"); UnityEngine.PlayerPrefs.Save(); return \"test token in place\";"; }

# ---------- Input ----------

# Presses and releases one key: key Q  (Input System Key names).
key() {
  ev "UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.$1)); return \"ok\";" >/dev/null
  sleep 0.3
  ev "UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState()); return \"ok\";" >/dev/null
  sleep 0.4
}

# Clicks a UI Toolkit element. $1 = GameObject with the UIDocument (e.g. HUD, Frontend), $2 = C# Vector2 in panel
# space (use byname/byclass), $3 = mouse button (0 left, 1 right).
uiclick() {
  ev "var root = UnityEngine.GameObject.Find(\"$1\").GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement; var vt = root.panel.visualTree; UnityEngine.Vector2 a = $2; int btn = ${3:-0};
    void Send(UnityEngine.EventType t) { var e = new UnityEngine.Event { type = t, mousePosition = a, button = btn, clickCount = 1 }; UnityEngine.UIElements.EventBase pe = t == UnityEngine.EventType.MouseDown ? UnityEngine.UIElements.PointerDownEvent.GetPooled(e) : t == UnityEngine.EventType.MouseUp ? UnityEngine.UIElements.PointerUpEvent.GetPooled(e) : UnityEngine.UIElements.PointerMoveEvent.GetPooled(e); using (pe) vt.SendEvent(pe); }
    Send(UnityEngine.EventType.MouseMove); Send(UnityEngine.EventType.MouseDown); Send(UnityEngine.EventType.MouseUp); return \"clicked\";"
}

# Panel-space centre of an element: by name, or by USS class and index.
byname() { echo "UnityEngine.UIElements.UQueryExtensions.Q(UnityEngine.GameObject.Find(\"$1\").GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement, \"$2\").worldBound.center"; }
byclass() { echo "UnityEngine.UIElements.UQueryExtensions.Query(UnityEngine.GameObject.Find(\"$1\").GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement, null, \"$2\").AtIndex(${3:-0}).worldBound.center"; }

# ---------- Screenshots ----------

# Game view to Assets/Temp/<name>.png (read it with the Read tool). Remove with cleanshots before committing.
shot() { unity command capture_game_view --save_path "Assets/Temp/$1.png" --width 1600 --height 900 --no-banner >/dev/null 2>&1; }
cleanshots() { rm -rf "$MOBA_TEST/Assets/Temp" "$MOBA_TEST/Assets/Temp.meta"; }

# ---------- Probes (frame-by-frame measurements) ----------
# CLI calls take ~1 s each, too slow to watch anything quick. A probe runs inside the Editor instead: it hooks
# EditorApplication.update, writes its findings to SessionState "probe", and sets it to anything but "running" when done.
#   ev "$(cat my-probe.cs)"; probe_wait 60
probe_wait() {
  local r
  for i in $(seq 1 $(( ${1:-60} / 3 ))); do
    sleep 3
    r=$(ev 'return UnityEditor.SessionState.GetString("probe", "none");')
    echo "$r" | grep -q '"running"' || { echo "$r"; return 0; }
  done
  echo "still running: $r"; return 1
}

# ---------- Matches, maps and bots ----------

# Rebuilds every scene (MOBA > Rebuild All Scenes) and waits for it. The eval call itself times out after 5 s while the
# build carries on, so this waits for the builder's "Built N scenes" line. Not in play mode.
rebuild_scenes() {
  local line
  clearconsole
  ev 'Moba.EditorTools.GameBuilder.BuildAll(); return "built";' >/dev/null 2>&1
  for i in $(seq 1 90); do
    line=$(unity command console --no-banner 2>&1 | grep -oE '\[GameBuilder\] Built [0-9]+ scenes[^"]{0,200}' | tail -1)
    [ -n "$line" ] && { echo "$line"; errors | grep -v "timed out\|Pipeline" | head -5; return 0; }
    sleep 5
  done
  echo "no 'Built N scenes' line after 7.5 min: check the console"; return 1
}

# Builds one map's scene ($1 = map id), the catalog and the build settings, and leaves the other scenes and the prefabs
# alone. Takes a few seconds. Not in play mode.
#   build_map tidewater
build_map() { clearconsole; ev "Moba.EditorTools.GameBuilder.BuildMap(\"$1\"); return \"built $1\";"; errors | head -5; }

# Starts an offline PvE match (in play mode). $1 = map id (classic, zones, delve, breach, tidewater, skyreach, frontier, gloamwood, ironpass, clockwork), then heroes:
# the first half play Blue, the rest Red; the first is yours, the others bots. Default: kael against vesh.
#   play; pve tidewater kael oren ilsa vesh torvald nyx
pve() {
  local map="$1"; shift
  local heroes=("$@")
  [ $# -eq 0 ] && heroes=(kael vesh)
  local n=${#heroes[@]} blue=$(( (${#heroes[@]} + 1) / 2 )) adds="" i
  for i in $(seq 0 $((n - 1))); do
    local team=Blue; [ "$i" -ge "$blue" ] && team=Red
    local bot=true; [ "$i" -eq 0 ] && bot=false
    adds+="Moba.MatchSettings.Lineup.Add(new Moba.LobbySlot { team = Moba.Team.$team, heroId = \"${heroes[$i]}\", isBot = $bot, isLocal = $([ "$i" -eq 0 ] && echo true || echo false) }); "
  done
  local scene="Map_${map^}"
  ev "Moba.MatchSettings.Mode = Moba.MatchMode.PvE; Moba.MatchSettings.Lineup.Clear(); $adds UnityEngine.SceneManagement.SceneManager.LoadScene(\"$scene\"); return \"loading $scene\";" >/dev/null
  local r
  for i in $(seq 1 20); do
    sleep 2
    r=$(evv "if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != \"$scene\" || Moba.GameManager.Instance == null || Moba.GameManager.Instance.heroes.Count == 0) return \"loading\"; return \"$scene: \" + Moba.GameManager.Instance.heroes.Count + \" heroes\";")
    [ "$r" != "loading" ] && { echo "$r"; return 0; }
  done
  echo "$scene didn't load in 40 s: $r"; return 1
}

# A full 3v3 match with every hero played by a bot, recorded by scripts/botmatch.cs (in play mode, from the Frontend).
# $1 = map id, $2 = match minutes to watch (default 12), $3 = game speed (default 5), then the heroes (default
# kael oren ilsa | vesh torvald nyx; first half Blue). Prints what was taken, levels, the longest any hero stood still,
# and the state of each hero that stood still 20 s or more. Between two matches: stop; play.
#   play; botmatch clockwork            stop; play; botmatch skyreach 8 4 dagna oren ilsa vesh torvald nyx
botmatch() {
  local map="$1" secs=$(( ${2:-12} * 60 )) speed="${3:-5}" r=""
  shift; [ $# -gt 0 ] && shift; [ $# -gt 0 ] && shift
  local heroes=("$@"); [ ${#heroes[@]} -eq 0 ] && heroes=(kael oren ilsa vesh torvald nyx)
  pve "$map" "${heroes[@]}" >/dev/null || { echo "couldn't start a match on $map"; return 1; }
  ev "$(sed "s/__SECONDS__/$secs/" "$MOBA_TEST/.claude/skills/unity-playtest/scripts/botmatch.cs")" >/dev/null
  fast "$speed" >/dev/null
  # Speeds like 2.5 are fine for fast, but bash arithmetic is whole numbers only.
  for i in $(seq 1 $(awk "BEGIN { print int($secs / $speed / 3) + 60 }")); do
    sleep 3
    r=$(evv 'return UnityEditor.SessionState.GetString("botmatch", "none");')
    [ "$r" = running ] || break
  done
  fast 1 >/dev/null
  echo "== $map"; echo "$r" | sed 's/\\n/\n/g'
}

# Offline only: jumps the match clock to $1 seconds (objective timers, Tidewater's tide, Gloamwood's night). On a game server the clock is
# the server's.
matchtime() { evv "Moba.GameManager.Instance.SetMatchTimeFromServer(${1}f); return \"match time \" + Moba.GameManager.Instance.MatchTime.ToString(\"0\");"; }

# Game speed (Time.timeScale): fast 4 to watch bots play, fast 1 to go back.
fast() { evv "UnityEngine.Time.timeScale = ${1:-1}f; return \"time scale \" + UnityEngine.Time.timeScale;"; }

# A NavMesh path: status and length from "x,z" to "x,z". $3 = area mask (default all; -9 leaves out Tidewater's sandbars,
# -17 Skyreach's wind currents).
#   navpath "0,-48" "0,4"
navpath() {
  evv "UnityEngine.Vector3 a = new UnityEngine.Vector3($(echo "$1" | cut -d, -f1)f, 0f, $(echo "$1" | cut -d, -f2)f), b = new UnityEngine.Vector3($(echo "$2" | cut -d, -f1)f, 0f, $(echo "$2" | cut -d, -f2)f);
    int mask = ${3:--1}; UnityEngine.AI.NavMeshHit ha, hb;
    if (!UnityEngine.AI.NavMesh.SamplePosition(a, out ha, 2f, mask)) return \"start isn't on the NavMesh\";
    if (!UnityEngine.AI.NavMesh.SamplePosition(b, out hb, 2f, mask)) return \"end isn't on the NavMesh\";
    var p = new UnityEngine.AI.NavMeshPath();
    if (!UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, mask, p)) return \"no path\";
    float d = 0f; for (int i = 1; i < p.corners.Length; i++) d += UnityEngine.Vector3.Distance(p.corners[i - 1], p.corners[i]);
    return p.status + \" \" + d.ToString(\"0\") + \"m, ends at \" + p.corners[p.corners.Length - 1].ToString(\"0\");"
}

# A bot's state (name as on its hero, e.g. oren): position, health, lane waypoint, retreating, order, attack target.
bot() {
  evv "Moba.Bots.BotBrain b = null; foreach (var h in Moba.GameManager.Instance.heroes) if (h.name.ToLower().StartsWith(\"${1,,}\")) b = h.GetComponent<Moba.Bots.BotBrain>();
    if (b == null) return \"no bot called ${1}\";
    var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var T = typeof(Moba.Bots.BotBrain);
    var lane = (UnityEngine.Vector3[])T.GetField(\"_lane\", f).GetValue(b); int wp = (int)T.GetField(\"_waypoint\", f).GetValue(b);
    string way = lane == null || lane.Length == 0 ? \"no lane yet\" : \"waypoint \" + wp + \"/\" + (lane.Length - 1) + \" \" + lane[UnityEngine.Mathf.Clamp(wp, 0, lane.Length - 1)].ToString(\"0\");
    var u = b.GetComponent<Moba.Unit>(); var ag = b.GetComponent<UnityEngine.AI.NavMeshAgent>(); var hc = b.GetComponent<Moba.HeroController>();
    return b.name + (u.IsAlive ? \" at \" + b.transform.position.ToString(\"0\") : \" (dead)\") + \", health \" + (u.Health / u.maxHealth).ToString(\"0%\")
      + \", \" + way + \" (furthest \" + T.GetField(\"_furthest\", f).GetValue(b) + \")\"
      + \", retreating \" + T.GetField(\"_retreating\", f).GetValue(b) + \", heading for \" + (ag.hasPath ? ag.destination.ToString(\"0\") : \"nothing\")
      + \", attacking \" + (hc.AttackTarget != null ? hc.AttackTarget.name : \"nothing\");"
}

# Opens the start menu's Codex (in play mode, on the Frontend) and searches for $1 (optional). Prints the result
# count and shows the first entry in the list; shot afterwards to look at it.
#   play; codex tidewater; shot codex_tidewater
codex() {
  # The search goes into a C# string literal: escape backslashes and quotes.
  local q=${1//\\/\\\\}; q=${q//\"/\\\"}
  evv "var fc = UnityEngine.Object.FindObjectOfType<Moba.UI.FrontendController>(); if (fc == null) return \"no FrontendController: play from the Frontend first\";
    typeof(Moba.UI.FrontendController).GetMethod(\"ShowCodex\", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(fc, null);
    var root = fc.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
    UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.TextField>(root, \"codexSearch\").value = \"$q\";
    string count = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, \"codexCount\").text, shown = \"nothing\";
    var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var T = typeof(Moba.UI.FrontendController);
    var list = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, \"codexList\");
    if (list.contentContainer.childCount > 0)
      foreach (System.Collections.DictionaryEntry kv in (System.Collections.IDictionary)T.GetField(\"_codexRows\", f).GetValue(fc))
        if (kv.Value == list.contentContainer[0]) { T.GetMethod(\"SelectCodexEntry\", f).Invoke(fc, new[] { kv.Key }); shown = (string)kv.Key.GetType().GetField(\"Name\").GetValue(kv.Key); }
    return \"Codex: \" + count + \", showing \" + shown;"
}

# Settings Unity flips by itself (Unity Services toggle on builds/play). Never commit them.
revert_noise() { git -C "$MOBA_TEST" checkout -q -- ProjectSettings/UnityConnectSettings.asset 2>/dev/null; git -C "$MOBA_TEST" status --short ProjectSettings; }
