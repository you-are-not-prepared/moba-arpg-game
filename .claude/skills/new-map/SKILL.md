---
name: new-map
description: Add a new map (layout) to moba-arpg-game, or change an existing map's lanes, walls, brush, camps, objectives, light, props or map mechanic. Covers the LayoutSpec in GameBuilder, mirroring for fairness, terrain and NavMesh rules, map mechanics that change the map during a match (like Breach's cracked walls and Tidewater's tide), every place that lists the maps, and the test checklist (offline with bots, Docker game server, rejoining). Use when the user proposes a map (often from moba-arpg-ideas maps-and-layouts) or asks to rework one.
---

# New map (moba-arpg-game)

Maps are data. Each one is a `LayoutSpec` built by code; `GameBuilder.BuildMap("<id>")` (or **MOBA > Rebuild All Scenes**, `GameBuilder.BuildAll()`, for every map and prefab) turns it into `Assets/_Project/Scenes/Map_<Id>.unity` with its NavMesh, terrain meshes, post-processing volume and minimap picture. Never hand-edit those; change the builder and rebuild.

| File | What |
|---|---|
| `Editor/GameBuilder.cs` | `LayoutSpec`, `Layouts()` (the map list), `BuildMapScene` (ground, lanes, towers, spawners, shops, camera) |
| `Editor/GameBuilder.Terrain.cs` | The solid grid, walls, strips, brush, camps, lighting, sight grid (`MapTerrain`), minimap picture, mirroring helpers |
| `Editor/GameBuilder.Props.cs` | Code-made props per `PropTheme` (on wall tops, or small enough to walk over) |
| `Editor/GameBuilder.Objectives.cs` | Objective kinds, timers, `CreateObjectiveSpawner` |
| `Editor/GameBuilder.Breach.cs`, `GameBuilder.Tidewater.cs`, `GameBuilder.Skyreach.cs`, `GameBuilder.Frontier.cs`, `GameBuilder.Gloamwood.cs`, `GameBuilder.Ironpass.cs`, `GameBuilder.Clockwork.cs` | Maps with mechanics of their own: good examples to copy |

The proposals and pictures live in moba-arpg-ideas `maps-and-layouts/` (`mvp-layouts`, `mvp-objectives`, `tidewater-and-breach`, `three-more-maps`, `ironpass-and-clockwork`). Coordinates there are the game's metres.

## What every map has

- **140 × 140 m** (`MapHalfSize = 70`), 3v3, `BlueCore` and `RedCore`.
- **Lanes:** `Lane(name, points…)` from the Blue core to the Red core. Two towers per lane per team (at 0.17/0.33 and 0.67/0.83 along it); a lane's inner tower is protected by its outer one, the core by every inner one. Lane names become tower names (`Tower_Blue_West_Outer`) and creeps walk them. Bots pick a lane and follow it.
- **Walls** (`Line(points…)` in `spec.Walls`, a `WallLine` 4.5 m wide by default) block walking and sight. Each base gets a rim wall, open where lanes and strips leave it. Walls never cut into lanes, strips, decor circles or camps (the solid grid keeps them out).
- **Strips** (rivers, paths, bridges), **Decor** (flat coloured circles: zones, objective pits), **Floors** (rectangles walls may stand on).
- **Brush** (`Brush4`), **jungle camps** (`Points4`, 4–8 per map), **objectives** (`ObjectiveSpot { Kind, Position }`: `shard`, `shrine`, `shrine_<zone>`, `juggernaut`, `reliquary`, `guardian`, `outpost`, `cart_war`, `lever`).
- **Light** (`MapLighting`: sun, trilight ambient, post-processing, lamps with braziers or crystals), **colours** (`Ground`, `Lane`, `WallTop`, `WallSide`, `BrushColor`), **props** (`PropTheme`).
- `Id` is lowercase and stored in match history: don't rename it later. The scene is `Map_<Id>` with the first letter capitalised.
- **`Description`** (two or three sentences) is what players read about the map in champion select and the **Codex**: write it for them, not for the builder.

## Fairness: design one part, mirror it

Lay out one team's quarter (or half) and mirror it: `Walls4(first, second, lines…)`, `Brush4(…)`, `Points4(…)` with `MirrorX` (x → −x), `MirrorZ` (z → −z), `MirrorDiagonal` (x ↔ z) or `PointFlip`. Use the mirror that swaps Blue and Red for one of the two. Anything placed by hand (objectives, single strips) must be mirrored by hand. Then **check it**: NavMesh path lengths from both bases to every objective and camp should match within a metre or two (`navpath`, below).

## The traps

- **Only `Map`'s children are baked** into the NavMesh, and from **render meshes** (`NavMeshCollectGeometry.RenderMeshes`). A flat visual under `Map` is walkable ground; a renderer anywhere under `Map` counts, even one meant only as a look. Things the NavMesh must not see go outside `Map`.
- **Something that changes during a match** (a breakable wall, a sandbar) stays outside `Map`. Bake the NavMesh as if it were open, and close it at runtime with a carving `NavMeshObstacle` (`carveOnlyStationary = false`), as `CreateCrackedWalls` and the tide do. If it blocks sight, add its cells to the sight grid at build time and clear them at runtime (`MapTerrain.Open`); `FogOfWar` rebuilds its caches when `MapTerrain.Version` changes.
- **Ground layers** are flat and only millimetres apart, bottom to top (y in the builder): strips 0.001, floors 0.002, decor and camp ground 0.003, lanes 0.005, base pads 0.01, objective pits 0.007 inside their own object. A new layer needs its own height in that order; at the same height two layers flicker. Tidewater's water is below the ground (−20 mm), seen through a hole cut in the ground mesh.
- **Props** stand on wall tops or are small enough to walk over (grass, pebbles, shells): they never change walking or sight. Keep ground props out of anything special (water, bridges, objective pits) in the ground pass of `BuildProps`.
- **NavMesh areas:** 0 Walkable, 1 Not Walkable, 2 Jump, 3 Sandbar (Tidewater), 4 Wind (Skyreach's currents, only for bots). A new area gets a name in `ProjectSettings/NavMeshAreas.asset` through code, with `EnsureNavMeshArea`, and a const next to the code that uses it.
- **Bots and creeps** path with the NavMesh. A shortcut that only some units may use is an area plus an `areaMask` (see `Tide.UpdateAreaMasks`). Bots follow their lane's waypoints. A lane layout bots haven't seen (lanes in a ring, long detours) needs a bot test, because lane-following bugs show up there (#83 found one).
- **Places you can't walk to** (Skyreach's islands): Unity's partial paths end wherever suits the pathfinder, so orders go through `HeroController.GroundAt` and `WindCurrents.Reachable`, which stop at the island's edge on the way to the goal. Bots judge distance with `TravelSqr`.
- **State that isn't a timer** often needs no network code either: `ObjectiveSpawner` sends every spot's holder, progress (a float) and variant (a byte) four times a second. Ironpass's War Cart sends its place on the rails as progress, Clockwork's levers send the gates' state as the variant. Rejoining then works, with one catch: a client that just joined has no state for up to a quarter second, so it waits for `ObjectiveSpawner.HasServerState` before showing it. Otherwise the cart slides in from one end and the gates swing into place (see `WarCart` and `Gates`).
- **Walls that open and shut** (Clockwork's gates): take their cells once with `MapTerrain.OpenCellsIn` and switch them with `SetBlocked`, so the walls beside them stay. Push out whoever stands there before the obstacle carves, and give every room a way out in both states.
- **Give a straight lane points along it**, not only its ends: a bot coming back from the side rejoins at the last point no enemy tower covers.
- **Prop-heavy wall tops** make the terrain asset huge on a `Cave` map (most of it is solid): place nearly all of them near walkable ground, and compare the asset's size with the other maps'.
- **Timers need no network code:** `GameManager.MatchTime` is synced to game-server clients. A mechanic that follows match time can run the same on both sides; let only the server (`!NetSession.IsRemoteClient`) act on units, obstacles and objectives.
- **Things in the scene that break** need `MakeNetworked(go, moving: false)` so clients hear about them. A client that **rejoins** a running match removes scene units the server no longer spawns (`GameClient.OnSceneEvent`): make sure its own state (a gap, rubble) follows when that happens, without banners.
- **Game-server clients switch off a networked unit's scripts** (`NetworkUnit.DisableSimulation`). One that also draws or answers questions on the client (Gloamwood's `Lantern`) has to be marked `IVisualOnly`; offline tests don't show this.
- **A component with `RequireComponent(typeof(Unit))`** goes on after `ConfigureUnit`, or the object gets two units.
- **A new networked prefab** (like Frontier's outpost) has to be on the network prefab list: `CreateNetworkPrefabs`, as `GameBuilder.BuildOutpostPrefab()` does without rebuilding the others.
- **`build_map` doesn't rebuild objective prefabs.** It builds the scene, the catalog and the build settings. After changing an objective's prefab (its `Create<X>` method), run the prefab's own build step, which also updates the network prefab lists: `GameBuilder.BuildOutpostPrefab()`, `BuildWarCartPrefab()`, `BuildLeverPrefab()`. Or run `rebuild_scenes`. Check the `.prefab` file actually changed.
- **Nothing that moves through heroes gets a `NavMeshObstacle`.** A moving obstacle shoves agents along in front of it: the first War Cart pushed a hero standing on the rails all the way, and that hero kept the cart moving. Let heroes walk through it.
- **Nothing is won by a hero who stopped playing.** A player who leaves keeps their hero in the match, standing still (the server owns it), and so does a player who's AFK. Anything that counts heroes standing nearby (a capture ring, the cart, a lever) needs a test with a parked hero, with no bot brain and no orders. The cart must stop 5 m past them, and a lever must swap the gates once only (`Lever` keeps a list of who has to step off first).
- **Objective ids are read back to front** in match history, in the game and the backoffice: `shrine_ember` is the Ember Shrine and `cart_war` the War Cart. Pick an id that reads right that way. Ids are stored with every match, so never rename one that has been released.
- **Objectives in odd places:** an objective has to stand on the NavMesh where heroes can reach it, and its spot shouldn't be inside a decor pit that a later layer hides.

## The Codex

The start menu's **Codex** (`UI/FrontendController.Codex.cs`) shows every map from `MapLayoutCatalog`: its `Description`, the minimap picture with cores, lanes, objectives and camps drawn on top (`UI/CodexMapPicture.cs`), its lanes, objectives, camps and brush. `GameBuilder.Info(spec)` fills those fields of `MapLayoutInfo` (`Scripts/Match/MapLayout.cs`) when a map is built, so a plain new map needs nothing more. Hand-written text is needed only for what's new:
- **A new objective kind:** a topic in `CodexText.Objectives` (`UI/CodexText.cs`) whose `Id` is the kind, and a name in `ObjectiveNames` (`FrontendController.Codex.cs`). The Codex then lists the maps that have it.
- **A new map mechanic** (like `crackedWalls`, `hasTide`): a field on `MapLayoutInfo` set in `GameBuilder.Info`, a topic in `CodexText.Objectives` (if it's something to fight over) or `CodexText.Mechanics`, and a line plus a link in `MapEntry`.
- **A rule changed** (timers, rewards): the topic's text has the numbers too; keep it in step with the README.

## Every place that lists the maps

When a map is added, update all of these in the same PR:
- `Layouts()` in `Editor/GameBuilder.cs` (this also puts it in `MapLayoutCatalog.asset`, the build settings and the Codex on rebuild);
- the comments in `Scripts/Net/NetLobby.cs` and `Scripts/Net/GameServer.cs` (the server's random pool is the catalog itself, so nothing else there);
- `docker-compose.yml` (the `MOBA_MAP` comment);
- `README.md`: the status line (map count), the maps table, the objectives table, the props sentence, the `MOBA_MAP` values, and a paragraph for any map mechanic;
- this repo's skills that list maps (`unity-playtest`, `game-server-deploy`, this one);
- `docs/logic/objectives.md` when the map brings a new objective or mechanic (its source files, the timers table, a diagram), and `docs/logic/README.md`'s list;
- **another repo:** the backoffice's map filter (`MAPS` in moba-arpg-backoffice `src/pages/Matches.tsx`) and the backend's comment listing map ids (moba-arpg-backend `src/Moba.Api/Data/Entities.cs`). These aren't part of this PR. With the user's OK, each gets its own issue (new-issue skill) and PR into that repo's `dev`, after that repo's own check (the backoffice: `npm run build` and the filter in the browser; the backend: `dotnet build`). When the game is released, they're released with it (moba-ship's releases across repos).

`bash .claude/skills/new-map/scripts/maps_check.sh` checks all of these lists, including the other two repos when they're checked out next to this one, against the catalog. Run it after `build_map`.

## Steps

1. **Read the proposal** and its picture; check every point against the real constants (`LaneHalfWidth = 5`, `BaseRadius = 13`, wall width). Pin down gaps with the user.
2. **Branch** `content/<issue>-<map>-map` from `dev` (moba-ship), move the issue to In progress.
3. **The layout:** a `<Name>Layout()` method in a new `Editor/GameBuilder.<Name>.cs` (partial class), added to `Layouts()`. Data first, no new code.
4. **The mechanic** (if any): runtime code in `Scripts/Objectives/` (or where it fits), builder code in the map's file, hooks in `BuildMapScene` / `BuildTerrain` guarded by the spec's own field (`spec.Cracked.Count`, `spec.Lagoon != null`), so other maps don't change.
5. **Props and light:** a `PropTheme` case in `WallProp` (and the ground pass if needed), `MapLighting` values.
6. **Build** (`build_map <id>`, which leaves the other scenes out of the PR; `rebuild_scenes` only when a change affects them all), look at `Scenes/Map_<Id>_Minimap.png` (Red at the top), then test (below).
7. **README and the map lists**, commit, report to the user with screenshots and what differs from the proposal; push and PR on their word (moba-ship).

## Testing (unity-playtest and game-server-deploy helpers)

```bash
source .claude/skills/game-server-deploy/scripts/server.sh   # loads the unity-playtest helpers too
token_aside; testinput
build_map <id>                     # this map only (rebuild_scenes builds them all, and changes every scene's IDs)
play; pve <id> kael oren ilsa vesh torvald nyx   # 3v3, Kael yours, the rest bots
navpath "-48,-48" "24,24"          # length and status; run from both bases to every objective and camp
matchtime 55                       # jump the clock offline: objective timers, map mechanics
fast 4; bot oren; fast 1           # bots at 4x; a bot's lane state
shot <name>                        # look at it: walls readable against the ground? objectives visible?
```

Checklist:
- **Fair:** path lengths from both bases match; same for each team's camps and near objectives.
- **Walls and walking:** no unit ever stands inside a wall (or water); every objective, camp and shop is reachable.
- **Bots:** `play; botmatch <id>`, a full 3v3 bot match of 12 match minutes at 5x. It reports what was taken and the longest any hero stood still, with the state of each one that stood 20 s or more. Up to about 25 s at an enemy tower's edge, on the lane, is normal waiting for creeps. Longer, beside the lane, or with a cast or a camp it never gets to is a bug. A change to `BotBrain` is shared by every map, so run `botmatch` on two or three other maps too (`stop; play` between them).
- **A parked hero** at every objective that counts who stands nearby: see the traps.
- **The Codex:** `play; codex <map name>`, then `shot`: the picture is right side up (Red at the top), the objectives and camps sit where they are in the scene, the text reads well, and the links open the right topics.
- **The mechanic:** before, during and after, offline (`matchtime`), including the edge cases (a unit standing in the way, a leap or push landing there, dying there).
- **On the game server:** `build_server && deploy "$(map_override <id> 0)"` (no bots, so nobody else touches the objective), `pvp_join`, `pvp_wait_time` for the objective, check the mechanic syncs to the client. Then `pvp_rejoin '<C#>'` (pvp-e2e-test, a `tester_` account) after the map changed: the first frame of the map must not show a guess, and once the state is there it must show the map as it is.
- **After:** `stop; token_restore; cleanshots; revert_noise; deploy` (back to `random`), `tester_delete …`.
- There are no automated Editor tests in the repo (`unity command list_tests` finds none).
