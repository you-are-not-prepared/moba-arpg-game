// Bot match recorder, used by `botmatch` (unity.sh). Every hero is played by a bot (yours gets a BotBrain too, with
// isPlayer off: the player's hero only acts on what the team can see, so a bot brain on it stands still in front of
// camps hidden in the fog). It watches until the match ends or __SECONDS__ match-seconds have passed, then leaves a
// report in SessionState "botmatch": objectives taken, Clockwork's gate swaps, levels, the longest any hero stood
// within 2 m of one spot (not dead, not in base, not attacking), and the full state of a hero each time it passes
// 20, 30, 40... seconds standing.
var gm = Moba.GameManager.Instance; float start = gm.MatchTime, limit = __SECONDS__f;
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var T = typeof(Moba.Bots.BotBrain);
var log = new System.Text.StringBuilder(); var ids = new System.Collections.Generic.SortedDictionary<string, int>();
var at = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector3>(); var since = new System.Collections.Generic.Dictionary<string, float>(); var next = new System.Collections.Generic.Dictionary<string, float>();
float longest = 0f; string who = ""; int swaps = 0; bool hall = false;
foreach (var h in gm.heroes)
    if (h.GetComponent<Moba.Bots.BotBrain>() == null)
    {
        h.isPlayer = false;
        h.gameObject.AddComponent<Moba.Bots.BotBrain>().Init((UnityEngine.Vector3[])Moba.MapLayout.Current.info.lanes[0].points.Clone());
    }
string Field(Moba.Bots.BotBrain b, string name) { var fi = T.GetField(name, F); return fi == null ? "?" : "" + fi.GetValue(b); }
System.Action<Moba.Objectives.ObjectiveEventKind, int, Moba.Team> taken = (k, s, t) =>
{
    if (k != Moba.Objectives.ObjectiveEventKind.Taken) return;
    string id = Moba.Objectives.ObjectiveSpawner.Instance.spots[s].id + "/" + t; ids.TryGetValue(id, out int n); ids[id] = n + 1;
};
Moba.Objectives.ObjectiveEvents.Raised += taken;
UnityEditor.SessionState.SetString("botmatch", "running");
UnityEditor.EditorApplication.CallbackFunction f = null;
f = () =>
{
    bool end = !UnityEditor.EditorApplication.isPlaying || gm == null;
    if (!end)
    {
        float t = gm.MatchTime;
        var g = Moba.Objectives.Gates.Instance; if (g != null && g.HallOpen != hall) { hall = g.HallOpen; swaps++; }
        foreach (var h in gm.heroes)
        {
            string n = h.name; var p = h.transform.position;
            var core = h.Unit.team == Moba.Team.Blue ? Moba.MapLayout.Current.info.blueCore : Moba.MapLayout.Current.info.redCore;
            if (!h.Unit.IsAlive || !at.ContainsKey(n) || (at[n] - p).magnitude > 2f || (p - core).magnitude < 14f || h.AttackTarget != null)
            { at[n] = p; since[n] = t; next[n] = 20f; continue; }
            float s = t - since[n]; if (s > longest) { longest = s; who = n + " at " + p.ToString("0"); }
            if (s < next[n]) continue;
            next[n] += 10f;
            var b = h.GetComponent<Moba.Bots.BotBrain>(); var ag = h.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var lane = (UnityEngine.Vector3[])T.GetField("_lane", F).GetValue(b); int wp = (int)T.GetField("_waypoint", F).GetValue(b);
            var goal = lane[UnityEngine.Mathf.Clamp(wp, 0, lane.Length - 1)];
            string near = ""; foreach (var u in Moba.Unit.All) { float q = (u.transform.position - p).magnitude; if (u != h.Unit && u.IsAlive && q < 16f) near += u.name.Replace("(Clone)", "") + " " + q.ToString("0") + "m, "; }
            log.Append((int)t + "s " + n + " still " + (int)s + "s at " + p.ToString("0") + ", health " + (h.Unit.Health / h.Unit.maxHealth).ToString("0%")
                + ", waypoint " + wp + " " + goal.ToString("0") + " (furthest " + Field(b, "_furthest") + "), retreating " + Field(b, "_retreating")
                + ", pending cast " + h.HasPendingCast + ", path " + (ag.hasPath ? ag.destination.ToString("0") + " " + ag.pathStatus : "none")
                + ", near: " + near + "\n");
        }
        end = gm.IsOver || t - start > limit;
    }
    if (end)
    {
        UnityEditor.EditorApplication.update -= f; Moba.Objectives.ObjectiveEvents.Raised -= taken;
        string took = ""; foreach (var kv in ids) took += kv.Key + " x" + kv.Value + ", ";
        string levels = ""; if (gm != null) foreach (var h in gm.heroes) levels += h.name.Split(' ')[0] + " L" + h.GetComponent<Moba.HeroProgression>().Level + " ";
        UnityEditor.SessionState.SetString("botmatch", (gm != null && gm.IsOver ? "match over" : "stopped") + " at " + (gm != null ? (int)gm.MatchTime : 0) + "s"
            + "\ntaken: " + (took.Length > 0 ? took : "nothing") + (Moba.Objectives.Gates.Instance != null ? "\ngate swaps: " + swaps : "")
            + "\nlevels: " + levels + "\nlongest still: " + (int)longest + "s " + who + "\n" + log);
    }
};
UnityEditor.EditorApplication.update += f;
return "recording";
