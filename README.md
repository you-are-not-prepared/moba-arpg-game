# Project MOBA (moba-arpg-game)

A MOBA with ARPG builds, made in Unity. It has classic MOBA structure (lanes, creeps, towers, destroy the enemy core) with Path of Exile–style buildcrafting: heroes buy spells in the shop, put them on Q/W/E, and socket mods that change how they behave.

**Status:** early prototype.
- **Playable:** PvE (3v3 against bots), 20 heroes, 10 map layouts, accounts with match history.
- **Game server (stage 4b):** PvP finds a match on a local game server in Docker. It has a queue and a shared champion select, runs the whole match, and records it on your account (see below).

The backend (accounts, settings sync, match history) lives in a separate repo: [you-are-not-prepared/moba-arpg-backend](https://github.com/you-are-not-prepared/moba-arpg-backend).

---

## Getting started

**Requirements**
- **Unity 6000.3.26f1** (Unity 6.3 LTS) with the Windows build support module.
- **Git LFS:** binary assets are stored with LFS. Run `git lfs install` once before cloning.
- *Optional:* the backend, for logging in. Without it, choose **Play offline**.

```bash
git lfs install
git clone https://github.com/you-are-not-prepared/moba-arpg-game.git
```

1. Open the folder in Unity Hub (Add → the cloned folder).
2. Open `Assets/_Project/Scenes/Frontend.unity`.
3. Press **Play**. Log in, create an account, or click **Play offline**.
4. **Find a match → PvE**, pick a hero and **Lock in**.

You can also open a map scene (`Map_Classic`, `Map_Zones`, `Map_Delve`, `Map_Breach`, `Map_Tidewater`, `Map_Skyreach`, `Map_Frontier`, `Map_Gloamwood`, `Map_Ironpass`, `Map_Clockwork`) and press Play to jump straight into a match. It starts with only your hero (the roster's first) and no bots.

### Running the backend and game server (Docker)

PvE and **Play offline** need neither. Logging in needs the backend, and **PvP** needs the game server (plus the backend to record matches).

**Requirements**
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running.
- For the game server: the **Linux Dedicated Server Build Support** module for Unity 6000.3.26f1 (Unity Hub → Installs → Add modules).
- Free ports: 8080 (API), 5432 (database), 7777/UDP (game server). All three only listen on `127.0.0.1`.

**1. Clone both repos into the same folder.** The VS Code tasks find the backend at `../moba-arpg-backend`.
```
Project MOBA/
  moba-arpg-game/
  moba-arpg-backend/
```
```bash
git clone https://github.com/you-are-not-prepared/moba-arpg-backend.git
```

**2. Build the game server in Unity: MOBA → Build Linux Server.** The Docker image is made from `Builds/LinuxServer`, which git ignores, so every clone needs its own build. Redo it after **Rebuild All Scenes** or changes to code the server runs, or the game won't match the server.

**3. Start everything.** In a terminal in this folder (Visual Studio: View → Terminal; Rider and VS Code have one too):
```bash
.\moba start
```
This starts the backend, then the game server. The first start takes a few minutes while Docker downloads and builds the images. Your database starts empty, so create an account on the game's login screen.

**The `moba` script** (`moba.cmd`, which runs `scripts/moba.ps1`)
| Command | Does |
|---|---|
| `.\moba start` | Backend, then game server. Rebuilds the images, so run it again after pulling changes or making a new server build |
| `.\moba stop` | Stops both (the data is kept) |
| `.\moba logs server` / `.\moba logs backend` | Follows a log (Ctrl+C stops following, not the server) |
| `.\moba status` | Shows what's running |

- Add `backend` or `server` to *start* and *stop* for just one, e.g. `.\moba start server`.
- Before starting anything, it checks that Docker is running, the backend is cloned next to this repo, and the server build exists.
- In `cmd` it's `moba start`, without `.\`. On Mac/Linux, install PowerShell 7 and run `pwsh scripts/moba.ps1 start`.
- **VS Code:** the same commands are tasks (Terminal → Run Task…: *Start all*, *Stop all*, *Status*, and *start/stop/logs* for the backend and the game server).

---

## The game

### Match flow
- **Start screen:** log in, play offline, see your match history, open the **Codex** (below).
- **Find a match:** choose **PvE** (3v3 against bots; your teammates are bots too) or **PvP** (find a match on the local game server: a short search, then champion select with the other players; see [Game server](#game-server-local-docker)).
- **Champion select:**
  - Each visit rolls a random map.
  - Both teams' picks are visible, and bots lock in one at a time.
  - A hero already taken by a teammate can't be picked.
- **Win** by destroying the enemy core.
  - Each lane has two towers per team; a lane's inner tower is protected while its outer tower stands.
  - The core is protected while any lane's inner tower stands.
- **End screen:** **Continue** (or R) opens the **match analysis**: both teams with K/D/A, CS, damage, spells, mods and items, then the map objectives taken, the same view as match history, offline too. **Back to menu** returns to the start screen.

### Maps
| Layout | Lanes | Notes |
|---|---|---|
| **Classic** | 3 (top, mid, bottom) | A river runs corner to corner through every objective; each team has two walled jungle rooms on each side of mid, 8 jungle camps, brush at the entrances and by the river. Warm afternoon light |
| **Zones** | 2 | Lanes bend through four zones (Ember, Grove, Frost, Storm), each with its own light; a middle path runs from each base to the Guardian, and outer paths lead round to the shard pits. 4 jungle camps, brush in the inner and outer jungle |
| **Delve** | 1 | A cave: solid rock with a mine shaft down to the deep core and back up, side chambers for the shards, the Juggernaut and the Reliquary, and a back tunnel from each base to the Reliquary. Dark, lit by torches and crystals |
| **Breach** | 3 (north, mid, south) | Mid runs through a walled ruined city: a plaza, alleys between ruined houses, the Reliquary in the vault and the Juggernaut in the armoury. The city is sealed at the start except for the mid gates; its **six cracked walls** can be broken (see below). 4 jungle camps and brush in the outskirts. Low dusk light, braziers in the city |
| **Tidewater** | 2 (west, east) | Two shore lanes round a lagoon, bases in the south and north. **Deep water blocks walking but not sight, spells or attacks.** Bridges lead from each base to the Guardian's islet and from each lane to its Shrine islet; at **low tide** sandbars rise across the lagoon (see below). 4 jungle camps, rocks and brush on the shore. Bright noon light |
| **Skyreach** | 1 | Floating islands in an open sky, bases in the west and east. The lane is a chain of small islands and bridges. **Open sky blocks walking but not sight, spells or attacks.** Each base has a walkway to two jungle islands; the Guardian's and the Reliquary's islands are joined to nothing: **wind currents** carry heroes there (see below). 4 jungle camps, cloud banks as brush. Bright high sun |
| **Frontier** | 2 (top, bottom) | Two long lanes round an open steppe, bases in the south-west and north-east, and no mid lane: low ridges, the Juggernaut in the middle and **four outposts** to capture (see below). 4 jungle camps, tall grass as brush. Low golden late-afternoon sun |
| **Gloamwood** | 3 (west, mid, east) | A dark forest, bases in the south and north; mid winds through the trees. It has **day and night**: at night everyone sees less far, except toward what stands in **lantern light** along the lanes (see below). 4 jungle camps and brush between the lanes. Soft green light by day, blue moonlight at night |
| **Ironpass** | 2 (north, south) | A snowed-in mountain pass, bases in the west and east, with a **railway** between them: the **War Cart** on it is pushed to the enemy's end (see below). The railway runs through a rocky cutting, open to a Shrine on each side of the middle. 4 jungle camps, frosted scrub as brush. Cold morning light, falling snow |
| **Clockwork** | 1 | Inside a brass machine, bases in the south and north: a straight great hall, the Guardian's chamber west of mid and the Reliquary's east of it, and a back gallery from each base. Two sets of **gates** decide whether the chambers open to the lane or to the galleries, and **levers** at mid swap them (see below). 8 jungle camps in the workshops and boiler rooms, banks of steam as brush. Warm lamplight |

The terrain is built from each layout's data (game#50; the plan is in moba-arpg-ideas `maps-and-layouts/mvp-layouts`), mirrored so both teams get the same map:
- **Walls and cliffs** block movement and **sight**: fog of war stops at them, and a unit behind one is hidden. Each base has a rim wall, open where the lanes (and paths) leave.
- **Brush** (all but Delve): a unit inside is hidden from enemies outside it, unless one of them is in the same patch or within 3m. Attacking or casting from brush shows the attacker for 1.5s. Towers don't see into brush. Bots treat walls and brush like fog: they don't go after heroes they can't see.
- **Jungle camps** (all but Delve): two monsters (300 health, 15 damage each) that fight together, first at 1:00 and back 1:30 after the camp is cleared. Each pays **35 gold and 60 XP** to the hero that lands the last hit. Bots take camps alone once they can win the fight (about level 3).
- **Cracked walls** (Breach, game#82; the plan is in moba-arpg-ideas `maps-and-layouts/tidewater-and-breach`): three in the city's north wall and three in its south wall, marked by glowing cracks and drawn orange on the minimap. Each has **1200 health** and only heroes and their summons damage it (creeps, towers and bots leave it alone). It blocks walking and sight while it stands; when it breaks, a banner says so and the gap stays open for the rest of the match, with rubble in it. The side ones open shortcuts from the outer lanes into the city; the middle ones open the vault and the armoury from outside. A cracked wall is a neutral unit (`UnitKind.Wall`, `Scripts/Objectives/CrackedWall.cs`) placed in the scene outside the baked NavMesh, with a carving obstacle; its cells are in the sight grid and open when it breaks (`MapTerrain.Open`). A player who rejoins a running match gets the map as it is: towers, cores and cracked walls destroyed before they rejoined stay gone (`Net/GameClient.cs`).
- **The tide** (Tidewater, game#83; same proposal): low tide every **2:00** for **40s**, first at **1:00**. Four sandbars rise across the lagoon's corners (shore to bridge) and two run from the shrine islets to the centre; the top bar shows "Low tide 0:42" / "Low tide: 0:31 left", a banner warns 10s before the tide goes out and before it comes back, and the minimap draws the sandbars while they're up. **Essence Shards** wash up on two of them with each low tide (instead of their own timer) and are gone when the water is back. The water takes 3s to come back; anyone still on a sandbar then is **washed to the nearest dry ground** (a short hop, no damage). Creeps and monsters never use sandbars; bots only when there's time to get across before the water returns. How it's built: the lagoon is cut out of the ground mesh, so no NavMesh is baked over the water, and the water you see lies just below the ground; the sandbars have a walkable surface under the water, baked as their own NavMesh area (`Sandbar`), closed by carving obstacles while the tide is in. The tide follows match time, so game-server clients need no messages for it (`Scripts/Objectives/Tide.cs`, `Editor/GameBuilder.Tidewater.cs`).
- **Wind currents** (Skyreach, game#107; the plan is in moba-arpg-ideas `maps-and-layouts/three-more-maps`): ten currents, each joining two rings (2m) on different islands, both ways. Stand in a ring for **0.3s** and the wind carries you to the other one in **1.2s**: you can't act or be pushed on the way, but you can be hit, and the landing ring glows 0.5s before you arrive. Step out of the ring before riding again; a stunned, rooted or channeling hero isn't carried. Pushes, leaps and Blink end at an island's edge, and an order to somewhere you can't walk to takes you to the edge of your island on the way there. Creeps and monsters never ride; bots ride where their path goes. How it's built: the islands are the only ground in the scene, so no NavMesh is baked over the sky; the currents are NavMesh links in an area of their own (`Wind`) that only bots path over (`Scripts/Objectives/WindCurrents.cs`, `Editor/GameBuilder.Skyreach.cs`).
- **Outposts** (Frontier, game#107; same proposal): four timber forts that open at **2:00** and are captured like a Shrine (a 4m ring: 8s alone, 6s with two, 5s with three; twice as long when the enemy holds it). They can't be destroyed and pay nothing, but while your team holds one it **shoots** enemies within 6m (42 damage, 0.9 shots a second, creeps and summons before heroes), **reveals** 12m around it, and your heroes can **travel** to it: in your base, click it on the minimap (a white ring marks the ones you can go to) and stand still for **3s**. Moving, attacking, casting, a stun or fear, dying or losing the outpost ends it with no cooldown; after arriving it's **20s** before the next time. Everyone who can see the spot sees a ring where the hero will land. Bots capture the outposts near their lane when it's quiet and travel to them from base (`Scripts/Objectives/Outpost.cs`, `Waygate.cs`, `Editor/GameBuilder.Frontier.cs`).
- **Day and night** (Gloamwood, game#107; same proposal): a day of **2:30**, then a night of **1:30**, starting with day. The top bar shows "Night 1:20" / "Night: 0:42 left", and a banner warns 10s before each change, while the light fades. At night units see **60%** as far; towers, cores, Sentry wards and held Shrines keep their full sight. **18 lanterns** along the lanes each light 6m: whoever stands in lantern light is seen from as far as by day. **Three attacks by heroes** put a lantern out for **60s** (spells, creeps and towers do nothing to it, and nothing attacks it unless a player orders it); the minimap shows which ones are lit. **Essence Shards** appear at each nightfall (instead of their own timer). At night jungle camps pay **50% more** gold and XP and hit **25% harder**. At night bots stay out of the camps and off the Shrines, but finish a fight they started and go for the shards. Everything follows match time, so game-server clients need no messages for it; a lantern's state is its health (`Scripts/Objectives/DayNight.cs`, `Lantern.cs`, `Editor/GameBuilder.Gloamwood.cs`).
- **The War Cart** (Ironpass): a mortar on the railway, from **3:00**. Stand within 5m of it with no enemy hero there and it rolls toward the enemy's end: 1.2m a second alone, 1.5 with two, 1.8 with three. Heroes walk through it; one who stops pushing is left behind. With both teams there it stands still; left alone for **8s** it rolls back to the middle (0.6m a second). At the enemy's end (34m from the middle) it **shells the first standing tower of each of their lanes for 35%** of its full health (a tower that falls to it doesn't open the next one to the same salvo), or the core for 15% once no tower is left, and gives each hero on the team 75 gold and 75 XP. The next one comes **3:00** later. The team that pushed it last sees 9m round it; everyone sees where it is on the minimap. Up to two bots a team push it, or go to stop it. Clients get its place on the rails as the objective's progress, so it needs no messages of its own (`Scripts/Objectives/WarCart.cs`, `Railway.cs`, `Editor/GameBuilder.Ironpass.cs`).
- **Gates and levers** (Clockwork): two sets of gates, one always open and the other shut. **Gallery gates open** (as at the start): the galleries behind each base lead through the chambers and round the lane. **Hall gates open:** the chambers open to the middle of the lane, and the galleries are dead ends. From **1:30**, stand still at one of the two levers by mid for **2.5s**, not attacking, with no enemy hero there: the gates turn **3s** later (a banner says so), and both levers are locked for **40s**. Whoever pulled it has to step off before they can pull it again, so a hero left standing there doesn't keep swapping them. Shut gates block walking and sight, and are drawn on the minimap (amber for the hall, teal for the galleries). Every room keeps a way out in both states, and whoever stands in a closing gate is pushed clear. Bots open the hall when the Reliquary or the Guardian is up and two of them are there. How it's built: the NavMesh is baked through the gates and carving obstacles shut them, like Breach's cracked walls; their sight cells go on and off (`MapTerrain.SetBlocked`); clients read the state from the levers (`Scripts/Objectives/Gates.cs`, `Lever.cs`, `Editor/GameBuilder.Clockwork.cs`).
- **Lighting:** each map has its own sun, ambient light, lamps and post-processing (colour grading, bloom, vignette).
- **Minimap:** shows the map's picture: walls, river, paths, zones, brush and lanes.
- One solid grid (0.5m) gives the wall meshes, the NavMesh, the sight grid (`MapTerrain`, 1m) and the minimap picture, so they always agree (`Editor/GameBuilder.Terrain.cs`).
- **Props** are low-poly shapes made in code (`Editor/GameBuilder.Props.cs`), on the wall tops or small enough to walk over, so they never change walking or sight: trees and rocks on Classic; each zone's own on Zones (Grove trees, Ember glowing crystals, Frost snowy pines and ice, Storm stone pillars); stalagmites, braziers at the torches and glowing crystals on Delve; tiled roofs on the houses, battlements and broken columns on the city wall, sandstone rocks and dry bushes on Breach; palms on the rocks, shells and driftwood on the beach on Tidewater; white columns and small trees on the bases' rims of Skyreach; boulders, dry bushes and the odd lone tree on Frontier; dark crowded trees and boulders on Gloamwood; snowy conifers, slate and the railway's sleepers and rails on Ironpass; gears, boilers and pipes on Clockwork. Grass tufts and pebbles cover open ground outdoors.

### Map objectives
Seven kinds of neutral objective to fight over (game#51; the plan is in moba-arpg-ideas `maps-and-layouts/mvp-objectives`). Each map has two to four of them; the **outposts** (only on Frontier) and the **War Cart** (only on Ironpass) are described above:

| Map | Essence Shards | Shrines | Juggernaut | Reliquary | Guardian |
|---|---|---|---|---|---|
| **Classic** | 2, by the mid lane | 2, near the side lanes' corners | bottom jungle | | top jungle |
| **Zones** | 2, off the two lanes | 4, one per zone, with the zone's buff | | | the centre |
| **Delve** | 2, alcoves off the shaft | 1, at the deep core | below the deep core | a chamber between the arms | |
| **Breach** | 2, in the outskirts north and south | | the armoury (south of the plaza) | the vault (north of the plaza) | |
| **Tidewater** | 2, on sandbars, only at low tide | 2, on islets off the lanes | | | the centre islet |
| **Skyreach** | | | | 1, on the south island, only by wind | the north island, only by wind |
| **Frontier** | 2, in the two far corners | | the centre | | |
| **Gloamwood** | 2, in the jungle, at each nightfall | 2, between mid and the side lanes | | | |
| **Ironpass** | 2, behind the two lanes | 2, north and south of the railway | | | |
| **Clockwork** | 2, between mid and the hall gates | | | the east chamber | the west chamber |

The top bar shows each one's countdown or state ("Juggernaut 2:31", "Essence Shards up (Might)", "Shrines 2–1", "Guardian: yours"), a banner says when one appears or is taken, and the minimap marks the ones that aren't units (diamonds in the holder's colour).

- **Neutrals** (`Team.Neutral`, `UnitKind.Monster`) are enemies of both teams but never start a fight, and towers, creeps, bots and attack-move leave them alone: attack one on purpose. They fight whoever hits them, and walk home healing to full when pulled more than 12m from home or left with no one to fight for 4s (`Scripts/Objectives/NeutralAI.cs`). They show yellow on health bars and the minimap.
- **Rewards go to the whole team** that lands the last hit: every hero on it gets the full amount, dead or alive.
- **Essence Shards:** pickups that come in waves: at 1:00, then every 1:30 (a banner warns 10s before). Each wave puts a fresh shard on both spots, replacing one nobody took, so both are always the same kind, in a fixed rotation. Walk over one to take its buff for yourself: **Haste** (+30% movement speed for 30s), **Might** (+20% damage for 30s), **Renewal** (35% of health and mana back over 5s), **Aegis** (a 150 + 15 per level shield for 30s).
- **Shrines:** stone circles (4m) that open at 2:00. Stand in one with no enemy hero inside to capture it: 8s alone, 6s with two, 5s with three. One the enemy holds takes twice as long (their hold runs down first), and with heroes of both teams inside nothing moves. While held it reveals 12m around it and gives each hero on the team **1 gold and 2 XP a second**; on **Zones** it gives the zone's buff instead: **Ember** +8% damage, **Grove** +4 health a second, **Frost** 8% less damage taken, **Storm** +8% movement speed (a team holding several gets them all). Shrines never go away; they change hands.
- **Juggernaut** (Classic's bottom jungle, below Delve's deep core): 3500 health, 90 damage hits, and every 6s a **Slam** (1s warning, 3m, 120 damage and a 0.75s stun). Killing it gives each hero on the team 100 gold and 100 XP, and it rises on that team's side to walk the nearest lane: 3000 health, 60 damage, **three times as much to towers and cores**, and it ignores heroes unless they hit it. It appears at 4:00 and again 5:00 after it falls (as an ally or a neutral).
- **Guardian** (Classic's top jungle, the centre of Zones): the boss. 7000 health, 140 damage hits, **Cleave** (a 1.2s warning, then a 6m, 90° cone for 200), **Shockwave** when 2+ heroes are within 8m (every 10s, 120 damage and a 2m push), and it attacks 25% faster below 30% health. Killing it gives each hero on the team 150 gold and 200 XP, and those alive get the **Guardian's Blessing** for 2:00 (+15% damage, 15% less damage taken, +5 health a second), lost on death. It appears at 8:00 and again 6:00 after it falls.
- **Reliquary** (Delve, a chamber between the arms): a vault watched by three **Vault Keepers** (900 health, 45 damage; two melee, one ranged) who fight together. Once they are dead the vault glows, and a hero who stands at it for 3s opens it; taking damage starts the opening over, and an enemy hero there pauses it. Every hero on the team gets 150 gold and a **pick of 1 of 3 mods**, drawn from the shop's mods that fit their equipped spells: a panel on the left of the HUD shows them, and the hero takes one for free whenever they like (it waits while the inventory is full; bots take the first). It appears at 5:00 and again 6:00 after it is opened.
- **Bots** go for objectives near them when no enemy hero is around: they pick up shards, stand in shrines their team doesn't hold, and open a Reliquary whose keepers are dead. They fight the Juggernaut, the Guardian or the Vault Keepers only with another allied hero there, no enemy hero within 14m, and when a rough damage race (attack damage and health on both sides) says they'd win, so the Guardian waits for a team.
- **Match history** keeps every take (which objective, the team, the hero who took it or "the team", and when). The match analysis shows a count per team and the takes in order, and the backoffice shows them on the match's page.
- Spots, timers and prefabs are built by `Editor/GameBuilder.Objectives.cs`; each layout's `ObjectiveSpawner` spawns them (on the game server too, which sends clients the timers and banners).

### Heroes
Every hero has a **passive**, a **signature spell** in **Q** from the start, and **three ultimates to choose from** at the first ascension (level 6): two unique to the hero and one shared by every hero with the same base damage type and range. W and E are for spells you buy.
- **Signature spells** take the hero's damage type and look, sell back for their full price (300), and only that hero's shop (Signature section) sells them again.
- **R is reserved for the ultimate.** It has no rank before level 6; each ascension (6/11/16) raises it by one rank instead of a skill point.

| Hero | Passive | Signature (Q) | Ultimates (level 6) |
|---|---|---|---|
| **Kael**, Ranger | **Hunter's Mark:** every 3rd attack and every spell hit on a hero marks it for 4s (seen through fog and brush, +12% damage from him) | **Piercing Shot:** an arrow through every enemy in its path | **Skybreaker Arrow** (huge piercing, stunning arrow; 0.5s longer on a marked hero) · **Hawk Eye** (+range, +attack speed) · **Arrow Storm** |
| **Vesh**, Chronomancer | **Echo:** 1.5s after a spell hits, an echo hits again for 30% | **Chrono Bolt:** a hit shortens his other cooldowns by 1.5s | **Rewind** (resets Q/W/E) · **Time Stop** (freezes an area) · **Thunderstrike** |
| **Brann**, Artificer | Items give 10% more stats | **Deploy Turret:** a turret that shoots nearby enemy creeps and heroes for 8s (towers shoot it) | **Overcharged Sockets** (4th mod socket, passive) · **Bombardment** (3 blasts in a line) · **Meteor** |
| **Torvald**, Bulwark (melee) | **Bulwark:** allied heroes within 5m take 15% less; he takes it | **Shield Bash:** a cone that stuns for 1s | **Aegis Wall** (blocks projectiles) · **Unbreakable** (40–60% less damage taken) · **Whirlwind** |
| **Nyx**, Stalker (melee) | **Ambush:** after 2s unseen, the next attack or spell hit deals 35% more and silences for 1s | **Pounce:** a short leap that hits where she lands | **Bloodrush** (speed, refreshed on kills) · **Shadow Execute** (dash; +15% of missing health) · **Whirlwind** |
| **Thessa**, Windrunner (melee) | Each spell cast: +25% move speed for 2s | **Gale Step:** a dash through enemies, hitting each one; 2 charges | **Eye of the Storm** (free, faster spells; charges recharge twice as fast) · **Gale Force** (wide slowing wave) · **Tempest** |
| **Oren**, Ember Duelist (melee) | Attacks build Heat; at 5 the next attack bursts. **Cauterize:** his burns heal him for 40% | **Searing Strike:** a burning cone that adds 2 Heat | **Blazing Leap** · **Phoenix Form** (attack speed, 2 Heat per attack) · **Inferno** |
| **Ilsa**, Frostwarden (melee) | **Permafrost:** attacks and spell hits add Chill (6% slow each); 5 Chill freezes for 1s | **Frozen Strike:** a cone that adds 2 Chill | **Glacial Prison** (freeze area) · **Avalanche** (wide piercing stun) · **Frost Nova** |
| **Maela**, Grovekeeper | Spell hits heal the nearest ally for 15% of the damage | **Mending Seed:** heals an allied hero | **Sanctuary** (healing grove) · **Second Bloom** (an ally survives a killing hit at 1 health and heals 30%) · **Overgrowth** |
| **Corvin**, Stormcaller | Every 4th spell is charged and chains | **Storm Orbs:** 3 orbs circle him for 5s, each hits the first enemy it touches | **Thunderhead** (storm cloud) · **Chain Storm** (chains 5 times) · **Thunderstrike** |
| **Dagna**, Ironclad (melee) | **Iron Will:** when a stun, root or taunt ends, Unstoppable for 2s (every 12s), 10% less damage while Unstoppable | **Rampage:** an Unstoppable charge; knocks enemies aside and stuns the first hero | **Siege Breaker** (Unstoppable leap, stun) · **Unstoppable Force** (Unstoppable, faster, attacks push) · **Whirlwind** |
| **Halvard**, Stormhammer (melee) | **Live Wire:** spell hits tether him to the hero; if it stays within 6m for 2.5s, damage and a stun | **Storm Hammer:** a thrown hammer; recast to dash to what it hit | **High Voltage** (faster tethers, attacks arc) · **Storm Anchor** (tethers heroes to a spot, then pulls and stuns) · **Stormbreak** |
| **Eira**, Frostblade (melee) | **Cold Steel:** +15% attack damage on slowed enemies, slows last longer | **Frostcut:** a slowing dash; recast to snap back to her afterimage | **Shatterpoint** (lunge, 3 cuts, snap back) · **Deep Winter** (faster attacks that slow and cleave) · **Frost Nova** |
| **Calla**, Bloomcaller | **Renewal:** heals and shields on others 15% stronger; her cleanses heal 4% per effect removed | **Purifying Bloom:** cleanses an ally, then shields them | **Garden of Dawn** (healing, cleansing garden) · **Petal Storm** (shield and speed for allies around her) · **Overgrowth** |
| **Mirela**, Rimeshaper | **Cold Front:** enemies within 1.5m of her ice are slowed 20% and take 10% more from her spells | **Ice Wall:** a wall of ice that blocks walking for both teams | **Frozen Ring** (a ring of ice traps whoever is inside) · **Glacier** (a wall that slides forward, pushing) · **Blizzard** |
| **Ottar**, Snarewright | **Snare Mastery:** enemies caught in his traps are revealed for 4s and take 15% more from him | **Briar Trap:** a hidden trap that roots and hurts; up to 3 | **Killing Field** (6 armed traps round a spot) · **Deadfall** (a big hidden trap: area damage and stun) · **Overgrowth** |
| **Wren**, Wind Sage (melee) | **Still Mind:** crowd control on her and allies within 6m is 20% shorter | **Changing Winds:** swap places with a hero; an enemy is hurt and slowed, an ally shielded | **Second Wind** (allies heal part of their missing health, move faster) · **Whirling Kick** (pushes enemies away, stuns where they land) · **Tempest** |
| **Sable**, Skyhunter | **Steady Aim:** after standing still for 1s, +2m attack range and 15% more attack damage until she moves | **Long Draw:** hold to draw, release to fire; a full draw goes further, hits harder and passes through creeps and the first hero | **Horizon Shot** (a 30m shot after a 1.5s aim both teams see) · **Updraft** (leap back; the next Long Draw is full at once) · **Cyclone** |
| **Varga**, Pyromancer | **Burnout:** Fervor (0-100) instead of mana: casting raises it, each point is 0.3% more spell damage, at 100 she burns out (no spells for 2.5s) | **Flare:** a fast fireball; at 60+ Fervor it leaves the ground burning | **Supernova** (a blast round her, 1% more per Fervor, then Fervor 0) · **Wildfire** (6s: can't burn out, double bonus) · **Meteor** |
| **Fen**, Wildheart (melee) | **Wild Shape:** a tough Bear (less damage taken, regenerates, slower) or a quick Wolf (faster attacks and moves, more damage taken) | **Shift:** Bear: Maul (a slowing slam); Wolf: Lunge Bite (a dash and root); then he changes form | **Primal Fury** (both forms, Shift every 2s) · **Thornhide** (attacks on him hurt the attacker) · **Bramble Ring** |

**Shared ultimates** (by base damage type and range; they take the hero's look):

| Physical, ranged | Physical, melee | Lightning, ranged | Lightning, melee | Fire, ranged | Fire, melee | Air, ranged | Air, melee | Frost, melee | Frost, ranged | Nature, ranged | Nature, melee |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Arrow Storm: a wide area, slows | Whirlwind: hits all around twice a second, +15% speed | Thunderstrike: an area stun | Stormbreak: an area stun, then static that arcs for 3s | Meteor: a big area, burns | Inferno: a burning aura | Cyclone: a wide area after a moment, 50% slow | Tempest: winds all around for 4s, 30% slow | Frost Nova: a burst all around, 3 Chill (a 35% slow without Permafrost) | Blizzard: a wide area for 4-5s, 40% slow | Overgrowth: roots an area | Bramble Ring: a 4m ring for 4s; crossing it hurts and roots |

The kits are built in `Assets/_Project/Editor/GameBuilder.Kits.cs` (signatures, new and shared ultimates) and `GameBuilder.cs` (the original ultimates); the second ten heroes, their spells and trees in `GameBuilder.HeroesRound2.cs`, `GameBuilder.HeroesRound2Walls.cs` and `GameBuilder.HeroesRound2Shapes.cs`.

Building blocks the heroes added (the shop spells added more, below): **slows** (a status like stun and burn, shown as an icy border on health bars), **ground zones** (`ZoneSpell`: warning ring, freeze, slow, damage, ally healing and speed), a **leap** (`LeapSpell`), **chain lightning** on spell hits, timed buffs (`SpellStorm`, `StormCloud`, `BurningBlades`, and the generic `BuffSpell`/`Buff`: attack speed, range, movement speed, damage reduction, Heat), self-centred auras (`AuraSpell`), heals (`HealSpell`: one ally or everyone around), incoming damage reduction (`Unit.incomingDamageMultiplier`), and `SpellEvents.Hit` for passives that react to spell hits. Projectile spells can also slow, chain and refund cooldowns; Burst can stun, slow, burn and fire several blasts in a line; melee spells can stun, execute, slow, add Heat and add Chill.
- **Chill** (`Chill`, from Ilsa's `PermafrostPassive`): stacks that slow a little more each, shown as frost pips under the health bar; enough of them freeze the target (a stun), then it can't be chilled for 4s.
- **Damage sharing** (`BulwarkPassive`, called from `Unit.TakeDamage`): part of an allied hero's damage goes to Torvald through `Unit.TakeSharedDamage` (his resistances, no second pass of the source's bonuses), with a gold tether. A faint gold ring (`BulwarkRing`) shows how far it reaches.
- **Silence** (`Silence`, from Nyx's `AmbushPassive`): no spells (`CastBlock.Silenced`); attacks and moving still work. A purple cross after the health bar. Nyx's body dims while Ambush is ready (`AmbushDim`).
- **Marks** (`Mark`, from Kael's `HuntersMarkPassive`): the marking team sees the hero through fog and brush (`Vision.CanSee`, `FogOfWar`), not through stealth. A green ring over the bar, for that team only.
- **Echoes** (`EchoPassive`): a spell hit repeats part of its damage on the same target a moment later.
- **Healing from burns** (`CauterizePassive`, called from `Burning`): Oren heals for part of what his burns deal, with orange tethers.
- **Death prevention** (`Blessing`, from Second Bloom's `HealSpell.blessSecondsByRank`): a killing hit leaves the blessed hero at 1 health and heals them, once. A ring of petals while blessed.
- **Orbiting orbs** (`StormOrbsSpell`, `OrbitingOrbs`): orbs circle the caster and hit the first enemy they touch; one cast for Static Charge. Clients get a look-only copy (`NetworkMatch.BroadcastOrbs`).
- **Summons** (`DeployTurretSpell`, `Turret`, the `Summon_Turret` network prefab, `UnitKind.Summon`): a turret with its own health that shoots creeps and heroes; towers target it like a creep, and its kills count for its owner (`Turret.Credit`). It turns to face what it shoots, on game-server clients too.
- **Spell charges** (`AbilityDefinition.charges`, Gale Step): the spell holds several casts, each recharging on its own; dots on the slot show the charges ready. Timed cooldown buffs (Eye of the Storm) make them recharge faster, and a talent can add one (`Talent.extraCharges`).
- **Unstoppable** (`Unstoppable`, `CrowdControl`): blocks and ends stuns, roots, slows, taunts, silences, Chill, tethers and pushes; every crowd-control `Apply` asks `CrowdControl.Duration` first (which also applies Still Mind). A bronze ring.
- **Tethers** (`Tether`, `WorldLook` link): a line from a source to a unit or a spot; it snaps beyond its range, and when it holds to the end its effect runs (Live Wire, Storm Anchor). Cleanse and Unstoppable break it.
- **Cleanse** (`CrowdControl.Cleanse`, Calla's `ShieldAllySpell`, `PulseZoneSpell`): removes crowd control, tethers, burns, afflictions and weaken at once.
- **Recast** (`AbilityCaster.OpenRecast`): after the first part, the slot casts a second part for a few seconds (instant, free) and the cooldown waits until it closes: Storm Hammer's dash, Frostcut's and Shatterpoint's snap back to the afterimage (`DashSpell.SnapTo`).
- **Synced looks** (`WorldLook`, `NetworkMatch.BroadcastWorldLook`): tethers, afterimages, aim lines, walls, traps and rings that last a while, shown on every client. Hero-specific state (forms, Fervor) goes in `NetworkHero`'s hero bits (`IHeroState`).
- **Talent hooks** (`TalentHook`, `HeroAscension.Hook`): a talent can carry named numbers (`"ironwill_seconds"`) that a passive or spell reads, for talents the standard upgrades don't cover.
- **Ice walls** (`IceWall`, Mirela's `IceWallSpell`): carving NavMesh obstacles that block walking for both teams for a few seconds; units where one rises move to the nearer side. Glacier's slides. Clients see a `WorldLook` Wall or SlidingWall.
- **Hidden traps** (`Trap`, Ottar's `TrapSpell`): arm after a moment, then wait for an enemy hero (Briar: or monster); his team sees them, enemies only within 1.5m (`WorldLook` Trap). Bots never see them.
- **Swaps** (Wren's `SwapSpell`): two heroes trade places at once (`DashSpell.SnapTo` on both).
- **Crowd-control reduction** (Wren's `StillMindPassive`, read by `CrowdControl.Duration`).
- **Hold to charge** (Sable's `LongDrawSpell`, `AbilityDefinition.HoldToCharge`): the key press starts it and opens the slot's recast; `HeroController` sends the recast at the cursor when the key comes up.
- **Fervor instead of mana** (Varga's `BurnoutPassive`): `AbilityCaster.UseFervor` turns the mana pool into Fervor, which casting fills; burned out blocks casting (synced in the hero bits).
- **Forms** (Fen's `WildShapePassive`, `ShiftSpell`): a kept-up buff per form, changed by Shift; the form reaches clients in the hero bits.

Melee heroes and creeps show each attack as a swing: the model lunges at the target while a slash arc sweeps across in front (`MeleeSwing`, shader `Moba/MeleeSlash`). On the game server, every player sees it.

### Damage types
Spells and ultimates deal one of six damage types: **Fire, Frost, Nature, Lightning, Physical, Air**. Auto attacks, creeps and towers stay untyped.
- **Resistances:** every hero has a resistance per type (e.g. Oren: Fire +25%, Frost -20%). They only change the damage the hero **takes**: Oren takes 25% less Fire damage and 20% more Frost damage. What a hero deals doesn't depend on its resistances.
- **Base damage type:** the hero's highest resistance. Champion select shows it with the full resistance hexagon; the Tab scoreboard and match details show it next to each hero.
- **Matchups:** the types form a cycle, in the hexagon's order: **Fire > Frost > Nature > Lightning > Physical > Air > Fire**. A typed hit on a hero deals +10% if its type beats the hero's base type, and -10% if the hero's type beats it. Creeps, towers and cores take every type normally.
- **Spell tooltips** name the type: "75 Fire damage".
- **Damage numbers** pop up over whatever your hero hits, in the hit's type colour (white for auto attacks), and over your hero as "-N" when it's hit (red when untyped). On the game server, the server sends each hit to the clients (`NetworkMatch`, only hits from or on a hero). They can be turned off in Options; their size follows the pop-up slider.
- **Spell colours:** every hero also has three spell colours (`HeroDefinition.spellColors`), used by the shop spells' looks (below).

| Hero | Base type | Hero | Base type |
|---|---|---|---|
| Kael | Physical | Thessa | Air |
| Vesh | Lightning | Oren | Fire |
| Brann | Fire | Ilsa | Frost |
| Torvald | Physical | Maela | Nature |
| Nyx | Physical | Corvin | Lightning |
| Dagna | Physical | Eira | Frost |
| Halvard | Lightning | Calla | Nature |
| Mirela | Frost | Ottar | Nature |
| Wren | Air | Sable | Air |
| Varga | Fire | Fen | Nature |

The numbers are in `GameBuilder.Heroes()` (`Res(...)`, `Colors(...)`); the cycle and type colours in `Scripts/DamageTypes.cs`.

### Ascension (levels 6, 11, 16)
At levels 6, 11 and 16 cards appear in the middle of the screen. The game keeps running, and you click one to choose.
- **Level 6: choose your ultimate.** One card per path, each the ultimate it gives (its type and numbers on the card). It goes into R, locked, at rank 1.
- **Levels 11 and 16:** two talents from that path. Each one makes the chosen ultimate stronger (damage, cooldown, duration, area or stun) **and** builds on the hero's passive (e.g. more Heat burst damage, a stronger Tailwind, another chain jump). Each also raises the ultimate's rank.
- **Ascension levels give no skill point:** Q/W/E get the 15 points from the other levels.

The trees are in `Assets/_Project/Editor/GameBuilder.Ascension.cs` (first versions, to tune). Bots pick at random. Your picks are listed in the portrait tooltip.

### Items, spells and mods
- **The shop** works only in your base, plus anywhere while you're dead. Selling refunds 70% (signature spells: 100%). Open it with **B** or the Shop button.
- **The inventory** has 8 slots, rearranged by dragging. Items, spells and mods all take a slot until equipped.
- **Spells:** drag one from the inventory onto Q, W or E. Ranks belong to the slot, so swapping spells keeps the rank.
- **Shop spells are blank slates** (`adaptive`): they deal the hero's base damage type, take its name and shape from that type, and its colours from the hero (`HeroDefinition.spellColors`). The shop shows what each becomes for you, e.g. "Bolt → Firebolt". The first 20 spells (game#48) are built in `Assets/_Project/Editor/GameBuilder.ShopSpells.cs` and the ones added in content round 2 (game#105) in `GameBuilder.ShopSpells2.cs`, all with first numbers, to be tuned:

  | Spell | What it does | Fire / Frost / Nature / Lightning / Physical / Air |
  |---|---|---|
  | **Bolt** (ranged) | Fast, narrow projectile: hits the first enemy | Firebolt / Frostbolt / Thorn Dart / Spark / Arrow / Wind Dart |
  | **Lance** (ranged) | 0.35s wind-up, then a very fast piercing line; up to +40% damage at max range | Solar Lance / Glacial Spear / Briar Spear / Lightning Lance / Ballista Bolt / Piercing Gale |
  | **Eruption** (ranged) | 3m circle erupts after 0.8s: stuns in the middle, slows the rest | Eruption / Ice Burst / Root Burst / Thunderclap / Boulder Drop / Downdraft |
  | **Blight** (ranged) | Curses the first enemy hit (damage over 5s); jumps to the nearest enemy if it dies cursed | Immolate / Frostbite / Venom / Overload / Barbed Shot / Suffocate |
  | **Miasma** (ranged) | 3m zone for 4s that damages and slows | Scorched Earth / Hoarfrost / Miasma / Static Field / Caltrops / Dust Storm |
  | **Snare** (ranged) | Slower projectile that roots the first enemy hit | Cinder Chain / Frost Shackle / Entangle / Static Bind / Bola / Air Shackle |
  | **Vortex** (ranged) | 3.5m circle: after 0.6s pulls everyone inside to the centre, hits and slows | Firewhirl / Maelstrom / Grasping Vines / Magnetize / Gravity Well / Vortex |
  | **Hook** (ranged) | Pulls the first enemy hit to you | Ember Chain / Ice Hook / Vine Lash / Arc Tether / Grappling Hook / Downwind |
  | **Seeker** (ranged) | Click an enemy: a slow orb follows it until it hits (lost if it gets 16m away or out of sight) | Flame Wisp / Frost Wisp / Firefly / Ball Lightning / Tracking Shot / Wind Wisp |
  | **Glaive** (ranged) | A blade flies out 10m and back to you, hitting every enemy it passes both ways | Sun Disc / Ice Disc / Briar Ring / Arc Disc / Glaive / Gale Disc |
  | **Barrage** (ranged) | Stand still and fire 6 bolts over 1.2s, each toward where the cursor is then | Ember Barrage / Hail Barrage / Thorn Spray / Spark Barrage / Rapid Fire / Gust Barrage |
  | **Surge** (ranged) | Hold to charge (up to 1.2s, slower meanwhile), release a cone wave: longer and harder the longer you held; a full charge pushes | Flame Surge / Frost Surge / Spore Surge / Static Surge / Force Wave / Gale Surge |
  | **Wither** (ranged) | 3m circle after 0.5s: damage, and heals and shields on the enemies are worth half for 5s | Ashfall / Numbing Frost / Wither / Nerve Shock / Rust Cloud / Stifle |
  | **Null Field** (ranged) | Small circle after 0.6s: damage and a silence | Smother / Still Frost / Hushing Spores / Null Field / Dampening Field / Vacuum |
  | **Hex** (ranged) | Flies through all but heroes; the first enemy hero hit becomes a small critter for 1-1.5s: no attacks or spells, slower | Salamander Hex / Snowhare Hex / Toad Hex / Moth Hex / Rat Hex / Sparrow Hex |
  | **Leash** (ranged) | Heroes only: damage and a 2s tether; still within 7m when it ends, they're hit again and stunned | Burning Leash / Frost Leash / Vine Leash / Static Leash / Chain Leash / Wind Leash |
  | **Rend** (melee) | Quick 60° strike; enemies bleed, up to 3 bleeds | Searing Cut / Rime Cut / Thorn Rake / Shock Slash / Rend / Razor Wind |
  | **Sunder** (melee) | 0.4s wind-up, then a 5m slam: stuns and weakens (+15% damage taken) | Magma Slam / Glacier Slam / Earthsplitter / Thunder Slam / Sunder / Sky Hammer |
  | **Charge** (melee) | Rush 8m; stops at the first enemy hero (damage + stun), pushes creeps aside; 30% less damage taken while charging | Blazing Charge / Frost Rush / Stampede / Thunder Rush / Charge / Gale Rush |
  | **Challenge** (melee) | Enemies within 4m can only attack you (taunt); you take 30% less damage for 4s | Ember Roar / Frost Roar / Wild Roar / Thunder Roar / Challenge / Howling Gale |
  | **Shadowstep** (melee) | Teleport behind an enemy; the next attack deals bonus damage + 10% of its missing health | Flame Step / Frost Step / Thicket Step / Blink Strike / Shadowstep / Wind Step |
  | **Riposte** (melee) | Block all damage for 1s; if a hero hit you, strike back around you and stun, otherwise half the cooldown back | Ember Parry / Ice Parry / Bark Parry / Static Parry / Riposte / Wind Parry |
  | **Drain Strike** (melee) | Strike an enemy, heal 50% of the damage (25% against non-heroes) | Cinder Drain / Frost Siphon / Life Drain / Siphon Strike / Bloodletting / Breath Thief |
  | **Leap Slam** (melee) | Leap up to 6m and slam down: damage and a slow around you | Flame Drop / Ice Drop / Root Drop / Thunder Drop / Leap Slam / Sky Drop |
  | **Whirl** (melee) | Spin for 1.5s while moving, hitting everything around you 3 times | Blaze Spin / Frost Spin / Thorn Spin / Static Spin / Whirl / Gale Spin |
  | **Latch** (melee) | A line that pulls you to the first enemy hit; a hero is stunned when you arrive | Flare Latch / Ice Latch / Vine Latch / Arc Latch / Latch / Wind Latch |
  | **Reap** (melee) | A wide strike; killing an enemy hero resets its cooldown, killing anything else gives 30% back | Ember Reap / Frost Reap / Harvest / Storm Reap / Reap / Wind Reap |
  | **Spiked Guard** (melee) | 4s of 15% less damage taken; enemy attacks on you take damage back | Ember Armor / Rime Armor / Thorn Armor / Static Armor / Spiked Guard / Gale Guard |
  | **Dread** (melee) | A roar: nearby enemies take a little damage and flee from you (no attacks or spells) | Dread Flame / Chilling Dread / Panic Spores / Shock Dread / Dread / Terror Gale |
  | **Mending Wave** (any) | Wide wave through everything: heals allied heroes, damages enemies | Phoenix Wave / Tidal Mend / Verdant Wave / Galvanic Wave / Mending Wave / Zephyr |
  | **Ward** (any) | Shields an allied hero or you for 3s; bursts on nearby enemies when it ends | Flame Ward / Ice Barrier / Barkskin / Static Shield / Iron Ward / Wind Ward |
  | **Rally** (any) | You and allied heroes within 7m: movement speed burst (fading) and attack speed for 4s | Battle Fervor / Cold Resolve / Wild Call / Overcharge / Rally / Fair Winds |
  | **Empower** (any) | 5s of faster attacks with bonus damage of your type; every 3rd one splashes | Flaming Edge / Frost Edge / Venom Edge / Charged Edge / Keen Edge / Wind Edge |
  | **Vanish** (any) | Invisible to enemies and faster; attacking or casting ends it, and that first hit deals more and slows. Enemy towers within 7m see you; enemy heroes within 4m see a faint shimmer | Smokescreen / Frost Mist / Camouflage / Flicker / Vanish / Fade |
  | **Blink** (any) | Teleport up to 6m toward where you aim, over walls too | Flame Blink / Ice Blink / Leaf Blink / Arc Blink / Blink / Wind Blink |
  | **Purify** (any) | Even while stunned, hexed or feared: remove every hold and damage over time from yourself, then Unstoppable 1s and faster | Cleansing Fire / Clear Ice / Purify / Discharge / Shake Off / Clear Wind |
  | **Lifeline** (any) | An ally (or you) heals over 4s, twice as fast while below 40% health | Kindle / Soothing Frost / Regrowth / Vital Spark / Field Dressing / Breath of Life |
  | **Soul Link** (any) | Link to an allied hero: 30% of the damage they take goes to you; held 4s, you both heal | Flame Pact / Frost Pact / Root Pact / Arc Link / Iron Pact / Wind Pact |
  | **Sentry** (any) | A ward (2 at a time) that gives sight and reveals stealth and traps nearby; 2 enemy attacks kill it | Watchfire / Ice Eye / Watchful Sapling / Static Sensor / Sentry / Wind Chime |
  | **Blinding Flash** (any) | A flash in a circle: damage, and the enemies' attacks miss for a while | Blinding Flare / Snow Blind / Pollen Cloud / Arc Flash / Sand Toss / Dust Devil |

- **Type effects:** the direct hits of the damaging shop spells (not damage over time or zones) add an effect from the damage type (`Scripts/Abilities/TypeEffects.cs`, first version): **Fire** burns for 20% more over 3s, **Frost** slows 15% for 1.5s, **Nature** heals you for 8% of the damage, **Lightning** arcs to one more enemy within 4m for 20%, **Physical** deals 15% more to targets below 40% health, **Air** pushes the target 1m back.
- **New statuses** (`Scripts/Statuses/`), shown on health bars: **root** (can't move, can still attack and cast; green border), **taunt** (can only attack the taunter; red border), **weaken** (takes more damage; dark red border), **affliction** (typed damage over time like bleeds and curses; purple border), **shields** (white part after the health), and from content round 2 **hex** (a small critter that can't attack or cast, 30% slower) and **withered** (heals and shields worth half) and **feared** (runs away, no attacks or spells) and **blinded** (attacks miss, "miss" shows), all on the shared `TimedStatus` base; plus a heal over time (Lifeline) and Soul Link's damage sharing. Also stealth, parry, wind-ups (`Channel`), stacking timed buffs (`TimedBuff`) and empowered attacks (`AttackBonus`). On the game server, `NetworkUnit` sends them all to the clients.

  The looks are built at runtime (`Scripts/Abilities/SpellLook.cs`, `SpellBurstEffect.cs`) from the tinted materials in `Resources/SpellLooks.asset`; on the game server they reach every client with the caster, so each player sees the right colours.
- **Mods:** drag one onto a spell to socket it. Each spell has 3 sockets; a mod only works if it suits the spell (its tooltip says which), and a spell can't hold the same mod twice. The shop sells 60: the first 30 (`Editor/GameBuilder.Mods.cs`, game#49) and content round 2's 30 (`Editor/GameBuilder.Mods2.cs`, game#106). Their effects apply to direct hits only (not to chain, sweep or bleed damage), and no mod triggers another. Spells whose damage only ticks over time (zones, auras, storm clouds) don't take the on-hit mods or Echo.

  | Group | Mods |
  |---|---|
  | **Projectile** | **Volley** (+2 projectiles, 20% less damage each) · **Fork** (splits on the first hit, ±30°) · **Pierce** (through enemies, 15% less damage) · **Chain** (the first hit jumps to 2 more within 5m for 50%) · **Velocity** (+40% speed, +25% range) · **Heavy Shot** (+50% size, +30% damage, 30% slower) |
  | **Area** | **Expanse** (+30% area, -10% damage) · **Concentrate** (-25% area, +30% damage) · **Echo** (ground-targeted: happens again 0.8s later for 50%) · **Shockwave** (pushes 1.5m from the centre) · **Implosion** (pulls 1m toward it) |
  | **Melee** | **Brutal** (+25% damage, no type effect) · **Reach** (+1m on melee area spells) · **Rupture** (bleeds 40% of the hit over 4s) · **Sweep** (single-target: 50% to others within 2m) · **Bloodthirst** (12% lifesteal) |
  | **Spells that hit** | **Infused** (+15%, type effect twice as strong) · **Finisher** (+40% below 35% health) · **Opener** (+35% above 90%) · **Duelist** (+25% vs heroes, -25% vs the rest) · **Crippling** (25% slow, 1.5s) · **Concussive** (0.35s stun, +30% cooldown) · **Weakening** (10% weaken, 3s) |
  | **Any spell** | **Quickened** (-20% cooldown, -15% damage) · **Efficient** (-35% mana) · **Momentum** (+25% movement speed fading over 2s after casting) |
  | **Duration / movement / ally** | **Prolonged** (+40% duration: zones, damage over time, buffs, shields, stealth, taunts) · **Evasive** (25% less damage taken for 2s after a movement spell) · **Bolstering** (heals and shields +30%) · **Sanctuary** (allies healed or shielded take 15% less damage for 3s) |
  | **Round 2** | **Detonate** (a projectile's first hit blasts 2m around for 40%) · **Farshot** (up to +30% by distance flown) · **Epicentre** (+30% in the inner 40% of an area) · **Primed** (Burst spells land 0.5s later, +35%) · **Aftermath** (the ground hit slows 25% for 2s) · **Wide Arc** (cones +40°) · **Follow-through** (the next attack adds 25% of the spell's hit) · **Marking** (heroes hit are revealed 3s) · **Culling** (kills enemy heroes left below 6%) · **Mana Leech** (4% max mana on the first hero hit) · **Shieldbreaker** (double damage to shields) · **Hastening** (allies healed, shielded or buffed +25% speed for 2s) · **Overflow** (overheal becomes a shield, up to 30% of the heal) · **Rebound** (a projectile flies back from its range for 50%) · **Guided** (projectiles curve toward enemies ahead) · **Relentless** (a hero kill gives back half the cooldown) · **Withering** (hits: 30% less healing for 3s) · **Contagion** (damage over time jumps 4m when its target dies) · **Nimble** (walk at 60% while channelling) · **Quickdraw** (channels and charges 30% faster) · **Focused** (crowd control can't stop the channel; 15% less damage meanwhile) · **Rigged** (Burst spells wait as a hidden trap, up to 20s) · **Pinning** (hits on slowed enemies root 0.75s) · **Exploit** (+25% to enemies under crowd control) · **Shred** (hits take 10 off a hero's resistance for 4s, twice at most) · **Binding** (the spell's crowd control lasts 25% longer) · **Unstoppable** (while the spell moves you, and 0.5s after) · **Return** (cast again within 2.5s to snap back) · **Twin** (a movement spell with 2 charges) · **Cleansing** (heals and shields remove slows, roots, Chill and damage over time) |

  Direct hits go through `SpellHit` (`Scripts/Abilities/SpellHit.cs`), which adds the damage bonuses and the on-hit effects; area bonuses (Epicentre, Aftermath, Wide Arc) in `SpellArea`; mods on allies in `AllyMods`; Echo and the after-cast buffs are in `AbilityCaster`. Mods that need a cone, a delayed area or a heal check the spell's `Traits`. Spells that deal no damage of their own (buffs, heals, stealth, taunts) say so with `DealsDamage`, which keeps damage mods off them.

### Economy and progression
- **Gold:** from last hits, tower kills and hero kills, plus 1 gold per second.
- **XP and levels:** XP comes from the kills you land (last hits on creeps, towers and heroes), up to level 18.
- **Ability ranks:** basic spells unlock ranks at levels 1/3/5/7/9 (a skill point every level except 6, 11 and 16); the ultimate ranks up with each ascension at 6/11/16.
- **Fountain:** standing in your own base restores 10% of health and mana per second.
- **Respawn:** after 5 seconds.
- **Fog of war:** you see what your team sees: sight stops at walls, and brush hides enemies (see Maps). Enemy units in the fog are hidden.

### Codex (start screen)
An in-game reference to everything in the game (game#88): **Codex** on the start screen opens it, **Back** returns.
- **Three columns:** the categories (Heroes, Spells, Ultimates, Items, Mods, Maps, Objectives, Mechanics, each with its count), the entries of the chosen one, and the selected entry's details.
- **Search** above the list filters entries across every category by name and text, including what an adaptive spell is called for each damage type ("firebolt" finds Bolt).
- **See also** buttons link entries to each other: a hero to its signature and ultimates, a spell to its hero, a map to its objectives, an objective to the maps that have it.
- **From the game's data**, so new content shows up on its own: heroes (stats, passive, signature, ultimates, ascension talents, base type and the resistance hexagon) from the roster; signature spells and ultimates from the heroes' kits (cooldown and mana over the ranks, rank-1 numbers, damage type, who gets it; shared ultimates are the `Ult_Shared_*` assets); shop spells, items and mods from the shop catalog (with the mods that fit each spell and the spells each mod fits); maps from `MapLayoutCatalog` (description, lanes, objectives, jungle camps, brush, cracked walls, tide, wind currents, outposts, day and night).
- **Map pictures:** each map's minimap picture with the cores, lanes, objectives (diamonds) and jungle camps (dots) drawn on top (`UI/CodexMapPicture.cs`). GameBuilder fills `MapLayoutInfo.minimap`, `objectives`, `jungleCamps`, `hasBrush`, `crackedWalls`, `hasTide`, `windCurrents` and `lanterns` from each layout, so a new map gets them when it's built.
- **Objectives and mechanics** have no data to read, so they are short hand-written topics in `UI/CodexText.cs` (Essence Shards, Shrines, Juggernaut, Reliquary, Guardian, cracked walls, the tide, wind currents, outposts, day and night, the War Cart, gates and levers; damage types, the damage cycle, resistances, type effects, ascension, brush and sight, jungle camps, towers and cores, neutrals, the shop, spells and mod sockets, gold and XP, statuses, fountain and respawn). Keep them in step with this README when the rules change; which maps have each objective still comes from the layouts.

### Scoreboard (hold Tab)
- One row per hero: level, K/D/A, CS, the four spells with their mod sockets, and the inventory.
- Team kill totals and the match time at the top.
- No gold, by design.
- **Assists:** you get one for damaging an enemy hero in the 10 seconds before a teammate kills them.

---

## Controls

Every control except Esc can be rebound in **Options → Controls**, which also holds the HUD size, quick-cast and damage-number settings.

| Action | Default |
|---|---|
| Move / attack | Right mouse button |
| Confirm target | Left mouse button |
| Attack move | A |
| Stop | S |
| Abilities | Q, W, E, R |
| Level up an ability | Ctrl + ability key |
| Toggle camera lock | Y |
| Center camera on hero (hold) | Space |
| Pan camera | Arrow keys (or screen edges when unlocked) |
| Zoom | Mouse wheel |
| Open / close shop | B |
| Scoreboard (hold) | Tab |
| Continue (end screen) | R |
| Options / cancel | Esc |

**Quick cast**, for spells and for attack move, fires immediately at the cursor with no targeting step. Turn it on in Options.

---

## Accounts and the backend

While logged in:
- **Settings:** options and keybinds are saved to your account and restored on login, including on another PC.
- **Matches:** each match is recorded when it ends, with level, K/D/A, CS, damage and final build for every player.
- **History:** **Match history** on the start screen shows your stats and recent matches. Click a match for full details, and hover items, spells and mods for their descriptions.
- **Cheats:** matches where the cheat menu was used stay in the history but don't count towards your stats.

To run the backend locally, see [moba-arpg-backend](https://github.com/you-are-not-prepared/moba-arpg-backend): Docker, then `docker compose up -d --build`.

**Backend settings**
- **Server address:** the game connects to `http://localhost:8080`. To use another server, set the PlayerPrefs key `moba.backend.url`.
- **HTTP vs HTTPS:** plain `http://` is allowed in the Editor and development builds only. Release builds need an HTTPS server.

**Saved data (PlayerPrefs)**
| Key | Holds |
|---|---|
| `moba.settings` | Options (HUD sizes, quick cast, damage numbers) |
| `moba.input.bindingOverrides` | Rebound controls |
| `moba.auth.token` | The remembered login session |
| `moba.backend.url` | Backend address override (optional) |

---

## Game server (local, Docker)

The game can run as a **server that runs the whole match**: movement, creeps, towers, bots, combat and respawns. The game connects to it as a client: it sends your orders (move, attack, attack move, stop, casts, rank-ups) and choices (buying, selling, drag and drop, ascension), and shows what the server says is happening. It uses Unity Netcode for GameObjects; the server is a headless Linux build of this same project.

**Run it** (first-time setup: [Running the backend and game server](#running-the-backend-and-game-server-docker))
1. In Unity: **MOBA → Build Linux Server**. This needs the *Linux Dedicated Server Build Support* module and writes to `Builds/LinuxServer` (ignored by git).
2. In this folder: `.\moba start server` (or `docker compose up -d --build`).
3. In the game: **Find a match → PvP**. You wait briefly while the server gathers players, then pick a hero in champion select and **Lock in**.

Without the Editor open, you can also build from the command line:
```bash
unity build --target StandaloneLinux64 --execute-method Moba.EditorTools.GameBuilder.BuildLinuxServerBatch .
```

**How the server behaves**
- **Queue:** the first player starts a 15-second wait for more players ("Searching… · 2 players found"). It ends early when the match is full (6 players).
- **Champion select:**
  - Players are dealt onto both teams in the order they joined, and bots take the free seats (up to `MOBA_BOTS` per team) and pick a moment apart.
  - Everyone sees every pick live, and nobody can take a hero their own team already has.
  - It ends 5 seconds after everyone has locked in, when the 60-second timer runs out (random heroes for anyone still picking), or when a player presses **Start now**.
  - Someone joining now takes a free or bot seat; someone leaving gives their seat to a bot.
- **Match:** only then does the server load the map, on everyone's screen. A running match only takes back players who left it (logged in, same account); anyone else is told to try again when it ends.
- **Map:** with `MOBA_MAP: random`, the server rolls a map when it starts, and again whenever the queue empties. Champion select shows it.
- The match stays paused until the first player joins.
- **Leaving:** a player who leaves keeps their hero in the match, standing still. Logging back in to the same server hands it back.
- **Recording:** logged-in players are identified with the backend through a join ticket. When a core falls, the server records the match on everyone's account; it then shows in their match history and stats.
- **Next match:** the server quits 15 seconds after the match ends, and Docker restarts it with a fresh one. Players still on the end screen go straight to the match analysis.
- It listens on UDP 7777, bound to `127.0.0.1`, so only this PC can join.

**Settings** (in `docker-compose.yml`)
- `MOBA_MAP`: `classic`, `zones`, `delve`, `breach`, `tidewater`, `skyreach`, `frontier`, `gloamwood`, `ironpass`, `clockwork` or `random`.
- `MOBA_BOTS`: bots per team for the seats players don't fill (0 = players only).
- `MOBA_PORT`: the UDP port.
- `MOBA_CHEATS`: `on` lets players use the cheat menu (without game speed). On in `docker-compose.yml` for local testing; set it to `off` before others play.
- `MOBA_BACKEND_URL` / `MOBA_BACKEND_KEY`: where to record matches, and the backend's game-server key.
  - The defaults match the local backend on this PC (moba-arpg-backend's `docker compose up`).
  - Without a key, nothing is recorded.
  - On a real server, set `GAME_SERVER_KEY` in a `.env` file here and in moba-arpg-backend (git ignores `.env`).

**Two players on one PC**
1. In Unity: **MOBA → Build Windows Client**. This writes `Builds/WindowsClient/MobaTest.exe` (ignored by git).
2. Start it as a second player. It looks for a match straight away, with no login (an anonymous player), and locks in the hero you name (or another one if its team already has it):
   ```bash
   Builds/WindowsClient/MobaTest.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -join vesh -name "Player 2"
   ```
   Without `-join`, it starts at the login screen like the normal game.
3. Within 15 seconds, search from the Editor (or another copy) as usual. Both players meet in the same champion select, on opposite teams.

**Useful commands**
- `docker compose logs -f game-server` follows the server log.
- `docker compose down` stops the server.
- PlayerPrefs `moba.gameserver.address` (`host:port`) points the game at a different server.

**What comes from the server**
- Stage 1: movement, attacks, creeps, towers, cores, health, gold, XP, levels, K/D/A, CS, deaths and respawns, the match result, and attack visuals.
- Stage 2:
  - spells and ultimates: casting (walking into range first), mana, cooldowns, ranks and skill points;
  - spell visuals: projectiles, explosions, the shield wall and the haste aura, plus stuns and burns;
  - the shop (buy and sell), the inventory and spell/mod drag and drop. The HUD shows a drag at once, and the server's result follows;
  - ascension choices;
  - every hero's kit, so the Tab scoreboard shows everyone's items and spells.
- Stage 3:
  - the match clock and the creep wave timer;
  - damage numbers, for the scoreboard and analysis;
  - match recording on the backend, as described above.

PvE stays fully offline as before.

**Important**
- **Re-run Build Linux Server after rebuilding the scenes:** in-scene objects are matched between server and client by IDs saved in the scenes.
- **Keep the Editor's build target on Windows:** if the Editor's build target is ever left on Linux Server, the Editor itself compiles as a server. The build helpers switch it back automatically.

## Releases and updates (Windows)

Players get the game once as a zip from the [releases page](https://github.com/you-are-not-prepared/moba-arpg-game/releases), extract it anywhere they can write to (not Program Files), and run `MobaTest.exe`. After that the game updates itself.

**What players see**
- The menu shows the game's version in the bottom-left corner.
- When a newer release is out, the login and start screens show a bar with the first lines of its notes, plus **Update now** and **Later**.
- **Update now** downloads the release and quits the game. A small window swaps the files and starts the new version.

**How it works**
- On every start (not in the Editor or on the game server), `GameUpdater` asks GitHub for the latest release.
- It only offers the release when its tag (`v0.2.0`) is newer than this build's **Player Settings → Version**.
- The update replaces the game's folders whole, so no old files stay behind. If it fails, it says so and links the releases page; the log is `%TEMP%\DefaultCompany\moba-test\update\install-update.log`.

**Publishing a release**
1. Merge what's going out into `main`.
2. In Unity, raise **Project Settings → Player → Version** (e.g. `0.1.0` → `0.2.0`), then **MOBA → Build Windows Client**. The build writes its version to `version.txt` next to the exe.
3. Publish it:
   ```bash
   .\moba release
   ```
   This zips `Builds/WindowsClient` as `MobaTest-Windows.zip` and creates the GitHub release `v<version>` on `main`. The notes list the PRs merged since the last release; use `-Notes "..."` to write your own. It refuses a version that's already released.

**Testing an update without publishing:** start a build with `-update-feed <url>`, where the URL serves the same JSON as GitHub's latest-release API (with a `MobaTest-Windows.zip` asset).

## Testing helpers

- **Cheat menu** (in a match, right side under Options):
  - +1 level and +10000 gold;
  - no mana costs and no cooldowns;
  - game speed: 1x / 2x / 4x / 8x.

  Using any cheat marks the match. On the game server the menu works when `MOBA_CHEATS` is `on`.
- **Test prices:** while `TestPrices` is `true` in `Assets/_Project/Editor/GameBuilder.cs`, every item, spell and mod costs **1 gold**.
- **Bot shopping:** for now, bots buy only one spell (the shop's first, Bolt) for Q: no items and no mods. Set `fullShopping` on `BotBrain` to bring back spells for every slot, mods and items. With 1-gold prices that means a full inventory at once, and matches end within minutes. The same goes for the bots on the game server. Set it to `false` and rebuild for real prices.
- **Test objective timers:** off (the real timers above). Set `TestObjectiveTimers` to `true` in `Editor/GameBuilder.Objectives.cs` and rebuild the scenes to have every objective appear 20s into the match and come back 30s after it falls (or is taken).
- **Test colours:** `TestKindColors` colours inventory tiles by kind (items orange, spells blue, mods green).

---

## Project structure

```
Assets/_Project/
  Editor/      GameBuilder: generates scenes, prefabs, heroes, items and materials (+ ascension talents)
  Heroes/      Hero definitions, the roster, signature spells and ultimates (generated)
  Items/       Items, spells, mods and the shop catalog (generated)
  Neutrals/    Spell assets for the neutral objectives (generated)
  Materials/   (generated)
  Prefabs/     Hero and creep prefabs (generated)
  Scenes/      Frontend + one scene per map layout, each with a baked NavMesh, terrain meshes, minimap picture and
               post-processing profile (generated)
  Scripts/
    Abilities/  Spell framework: AbilityCaster, AbilityDefinition, spells, mods, projectiles
    Bots/       BotBrain (hero AI)
    Heroes/     Hero mechanics: ascension, Aegis Wall shield, Bloodrush haste, isolation passive
    Statuses/   Root, taunt, weaken, affliction, shield, stealth, parry, channel, timed buffs, attack bonuses
    Items/      Inventory, shop, item catalog, loadout (equip/swap rules)
    Match/      Heroes, roster, map layouts and their terrain (MapTerrain: sight grid, brush), MatchSettings, MatchBootstrap
    Objectives/ Map objectives: neutral AI, spawner, team rewards, shards, shrines, Juggernaut, Guardian, Reliquary and its mod pick,
                jungle camps
    Net/        Game server: NetSession, GameServer (server boot), GameClient (joining), NetworkUnit/Hero/Match, NetItems (item ids)
    Online/     Backend client, accounts and settings sync, match recording and history
    Settings/   GameSettings (options) and GameInput (rebindable controls)
    *.cs        Core: Unit, Attacker, HeroController, CreepAI, TowerAI, FogOfWar, Vision (walls and brush), GameManager...
  Resources/   NetworkPrefabs (generated): prefabs the game server spawns
  Shaders/     Fog of war overlay, shield wall, ground ring
  UI/          UI Toolkit: HUD (+ inventory, cheats, scoreboard), options menu, frontend (+ history, Codex)
docs/logic/    Diagrams of the game logic: damage, casting, objectives, match flow (see its README)
```

### Generated content: edit the builder, not the assets

Scenes, prefabs, hero and item assets and most materials are generated by code. After changing heroes, items, maps or prefabs in `GameBuilder.cs`, run **MOBA → Rebuild All Scenes** in the Unity menu. To build only one map's scene, run `GameBuilder.BuildMap("<id>")`: the other scenes and the prefabs stay as they are.

Rebuilding overwrites the generated assets, so hand edits to them are lost. Asset GUIDs are kept, so references don't break.

---

## Workflow

- Each task gets a work branch from `dev` (`feature/…`, `content/…`, `fix/…`, …), which goes into `dev` through a pull request. Changes reach `main` through a pull request from `dev`.
- Issues are tracked on the org project board [moba-arpg](https://github.com/orgs/you-are-not-prepared/projects/1) with the statuses Backlog → Ready → In progress → Ready for QA → Done (or Cancelled).
- The details (issue statuses, branch names, reviews, releases, hotfixes, avoiding scene conflicts) are in [CONTRIBUTING.md](CONTRIBUTING.md).
- The backend repo works the same way.
