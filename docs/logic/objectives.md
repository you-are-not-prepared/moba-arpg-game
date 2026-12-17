# Map objectives

When objectives appear, how each one is taken, and what it gives (game#51).

**Source files:** `Assets/_Project/Scripts/Objectives/ObjectiveSpawner.cs`, `ObjectiveRewards.cs`, `EssenceShard.cs`, `Shrine.cs`, `Juggernaut.cs`, `Reliquary.cs`, `RelicPicks.cs`, `Guardian.cs`, `NeutralAI.cs`, `ObjectiveEvents.cs`, `WindCurrents.cs`, `Outpost.cs`, `Waygate.cs`, `DayNight.cs`, `Lantern.cs`, `WarCart.cs`, `Railway.cs`, `Gates.cs`, `Lever.cs`; the timers are set in `Assets/_Project/Editor/GameBuilder.Objectives.cs` (`ObjectiveKinds`), `GameBuilder.Tidewater.cs` and `GameBuilder.Gloamwood.cs`

Everything here runs on the server (or offline). Game-server clients get the timers, holders and progress from `ObjectiveSpawner` every 0.25 s and only draw them.

## Timers

| Objective | First spawn | Then | Kind of spot |
|---|---|---|---|
| Essence Shards | 1:00 (10 s warning) | every 1:30 | fixed waves |
| Shrines | 2:00 | never go away, change hands | normal |
| Outposts (Frontier) | 2:00 | never go away, change hands | normal |
| War Cart (Ironpass) | 3:00 (10 s warning) | 3:00 after it's delivered | normal |
| Levers (Clockwork) | 1:30 | never go away | normal |
| Juggernaut | 4:00 | 5:00 after its ally falls | normal |
| Reliquary | 5:00 | 6:00 after it's opened | normal |
| Guardian | 8:00 | 6:00 after it dies | normal |
| Shards on Tidewater | 1:00 (first low tide) | every 2:00, gone 43 s after they appear | fixed waves |
| Shards on Gloamwood | 2:30 (first nightfall) | every 4:00 (each nightfall) | fixed waves |

## The spawner

Each spot on the map follows one of two patterns.

```mermaid
stateDiagram-v2
    direction LR
    state "Normal spot" as N {
        [*] --> Waiting
        Waiting --> Held: match time ≥ next spawn
        Held --> Held: the Juggernaut's ally takes over the spot
        Held --> Waiting: the holder is gone<br/>(next spawn = now + respawn)
    }
    state "Fixed-wave spot (shards)" as F {
        [*] --> Before
        Before --> Up: first spawn
        Up --> Up: next wave (every respawn seconds)<br/>replaces a leftover
        Up --> Empty: picked up, or its lifetime ran out
        Empty --> Up: next wave
    }
```

## Essence Shards

```mermaid
flowchart LR
    A["Wave n spawns"] --> B["Kind = n mod 4:<br/>Haste, Might, Renewal, Aegis<br/>(every shard on the map the same)"]
    B --> C{"A living hero<br/>walks over it?"}
    C -- yes --> D(["That hero gets the buff:<br/>Haste +30% move speed, 30 s<br/>Might +20% damage, 30 s<br/>Renewal 35% health and mana over 5 s<br/>Aegis shield 150 + 15 × level, 30 s"])
    C -- "no, next wave" --> A
```

## Shrines

A team captures a shrine by standing in it (radius 4 m) with no enemy hero inside. Capture time: 8 s alone, 6 s with two, 5 s with three or more.

```mermaid
flowchart TD
    U["Every frame: count living heroes in the circle"] --> Q{"Who is inside?"}
    Q -- "nobody, or both teams" --> Z(["Nothing moves"])
    Q -- "only the owners" --> O["Their hold builds back up to full"]
    Q -- "only one other team" --> R{"Is there progress or a hold<br/>from someone else?"}
    R -- yes --> R1["Run it down first"] --> R2{"Down to 0?"}
    R2 -- yes --> R3["Shrine turns neutral;<br/>this team starts capturing"]
    R2 -- no --> Z
    R -- no --> C["Capture progress goes up"] --> C1{"Full?"}
    C1 -- yes --> C2(["Owned by this team<br/>(Taken event)"])
    C1 -- no --> Z
```

While a team owns a shrine, every hero on it gets **1 gold and 2 XP per second** (on Zones: the zone's buff instead: Ember +8% damage, Grove +4 health/s, Frost 8% damage reduction, Storm +8% move speed). A held shrine also reveals the area around it (12 m) to its team.

Taking a shrine from the other team takes twice as long, because their hold runs down first.

## Outposts (Frontier)

An outpost is captured exactly like a shrine (same ring, same times) and reveals 12 m, but pays nothing. While a team holds it:

```mermaid
flowchart TD
    subgraph Shooting
        S1["Every 1.1 s: enemies within 6 m,<br/>in sight, not hidden in brush or stealthed"] --> S2{"Still in range:<br/>the last target?"}
        S2 -- yes --> S4(["42 damage"])
        S2 -- no --> S3["Closest creep or summon,<br/>else the closest hero"] --> S4
    end
    subgraph Travelling
        T1["Hero in its base clicks<br/>the outpost on the minimap"] --> T2{"Held by its team, not stunned,<br/>channeling or leaping?"}
        T2 -- no --> TX(["Nothing"])
        T2 -- yes --> T3{"20 s since the last arrival?"}
        T3 -- no --> TN(["'You can travel again in N s'"])
        T3 -- yes --> T4["Stands still for 3 s;<br/>rings show at both ends"]
        T4 --> T5{"Moved, attacked, cast, stunned,<br/>feared, dead or outpost lost?"}
        T5 -- yes --> TI(["Interrupted, no cooldown"])
        T5 -- no --> T6(["At the outpost;<br/>20 s cooldown starts"])
    end
```

## Juggernaut

```mermaid
flowchart LR
    A["Juggernaut dies"] --> B{"Killed by a team?"}
    B -- no --> X(["Nothing"])
    B -- yes --> C["Every hero on the team:<br/>+100 gold, +100 XP"]
    C --> D["An allied Juggernaut rises for that team<br/>and walks the nearest lane, hitting structures"]
    D --> E["It now holds the spot:<br/>the respawn timer starts when it falls"]
```

## Reliquary

```mermaid
flowchart TD
    A["Reliquary spawns with its keepers<br/>(neutrals that fight as a group)"] --> B{"Keepers alive?"}
    B -- yes --> B
    B -- no --> C["Opener = closest living hero within 2 m"]
    C --> D{"Heroes of both<br/>teams in range?"}
    D -- yes --> D1["Paused"] --> C
    D -- no --> E["Opening goes up over 3 s"]
    E --> F{"Opener damaged,<br/>dead or left?"}
    F -- yes --> F1["Start over<br/>(possibly with a new opener)"] --> C
    F -- no --> G{"Done?"}
    G -- no --> D
    G -- yes --> H(["Opener's team: +150 gold each,<br/>and each hero is offered 3 mods to pick 1 for free.<br/>The vault is gone and the respawn timer starts."])
```

Relic picks are drawn from the shop's mods that suit at least one of the hero's spells. Picks wait while the inventory is full, and several openings queue up. Bots take the first option.

## Guardian

```mermaid
flowchart LR
    A["Guardian dies"] --> B{"Killed by a team?"}
    B -- no --> X(["Nothing"])
    B -- yes --> C["Every hero on the team:<br/>+150 gold, +200 XP"]
    C --> D(["Heroes alive get the Guardian's Blessing for 120 s:<br/>+15% damage, 15% damage reduction, +5 health/s<br/>(lost on death)"])
```

## Wind currents (Skyreach)

The Guardian and the Reliquary stand on islands with no way to walk there. Ten currents join the islands, each one two rings of 2 m, both ways.

```mermaid
flowchart TD
    A["Hero in a ring"] --> B{"Alive, not stunned, rooted,<br/>channeling or leaping?"}
    B -- no --> W["The 0.3 s start over"] --> A
    B -- yes --> C{"Player: not just landed here?<br/>Bot: does its path cross the sky?"}
    C -- no --> W
    C -- yes --> D{"Stood there 0.3 s?"}
    D -- no --> A
    D -- yes --> E["Carried to the other ring in 1.2 s:<br/>can't cast or be pushed, can be hit"]
    E --> F["0.5 s before landing<br/>the landing ring glows"]
    F --> G(["Landed: has to step out of the ring<br/>before the wind takes it again"])
```

An order to a place the hero can't walk to leads to the edge of its island on the way there (`WindCurrents.Reachable`). Creeps and monsters never ride.

## Day and night (Gloamwood)

Match time runs in rounds of 4:00: 2:30 of day, then 1:30 of night. Night changes what a unit sees (`DayNight.InSight`, used by `Vision` and the fog of war):

```mermaid
flowchart TD
    A["Does a unit see something<br/>at distance d?"] --> B{"d within its<br/>full sight?"}
    B -- no --> N(["Not seen"])
    B -- yes --> C{"Is it night?"}
    C -- no --> Y(["Seen, if no wall, brush<br/>or stealth hides it"])
    C -- yes --> D{"Is the viewer a tower,<br/>a core or a Sentry ward?"}
    D -- yes --> Y
    D -- no --> E{"d within 60%<br/>of its sight?"}
    E -- yes --> Y
    E -- no --> F{"Does the target stand within<br/>6 m of a lit lantern?"}
    F -- yes --> Y
    F -- no --> N
```

- **Lanterns:** the third attack by heroes puts one out; it lights itself again after 60 s. Only attacks that land count, not spells.
- **Jungle camps** at night: gold and XP × 1.5, damage × 1.25.

## The War Cart (Ironpass)

The cart starts in the middle of a 68 m railway. Every frame the server counts the living heroes within 5 m of it:

```mermaid
flowchart TD
    A["Heroes within 5 m of the cart"] --> B{"Who is there?"}
    B -- "both teams" --> S(["It stands still"])
    B -- "one team" --> P["It rolls toward the enemy's end:<br/>1.2 / 1.5 / 1.8 m/s with 1 / 2 / 3+ heroes"]
    B -- nobody --> N{"For 8 s?"}
    N -- no --> S
    N -- yes --> R(["It rolls back to the middle at 0.6 m/s,<br/>and is neutral once there"])
    P --> E{"At the enemy's end?"}
    E -- no --> A
    E -- yes --> T{"Any enemy tower<br/>that can be hit?"}
    T -- yes --> T1["The first standing tower of every lane:<br/>−35% of its full health"]
    T -- no --> T2["The core: −15% of its full health"]
    T1 --> G(["Every hero on the team: +75 gold, +75 XP.<br/>The cart is gone; the next comes in 3:00"])
    T2 --> G
```

The towers to hit are picked before the first shell lands, so an outer tower that falls to it doesn't open the inner one to the same salvo.

## Gates and levers (Clockwork)

One set of gates is always open and the other shut. The match starts with the gallery gates open.

```mermaid
stateDiagram-v2
    direction LR
    state "Gallery gates open<br/>(chambers join the back galleries)" as G
    state "Hall gates open<br/>(chambers join the lane)" as H
    [*] --> G
    G --> H: lever pulled, 3 s later
    H --> G: lever pulled, 3 s later
```

```mermaid
flowchart TD
    A["A lever, every frame"] --> L{"Gates turning, or turned<br/>less than 40 s ago?"}
    L -- yes --> L1(["Locked: the pull is 0"])
    L -- no --> B{"Heroes of both teams<br/>within 2 m?"}
    B -- yes --> B1(["The pull stays as it is"])
    B -- no --> C{"A hero there who stands still,<br/>isn't attacking, and hasn't pulled it<br/>since stepping on?"}
    C -- no --> C1(["The pull falls back,<br/>twice as fast as it went up"])
    C -- yes --> D["The pull goes up over 2.5 s"] --> E{"Full?"}
    E -- no --> A
    E -- yes --> F["Both levers lock; 3 s later the gates turn"]
    F --> F1["Opening gates: walking and sight at once"]
    F --> F2["Closing gates: sight blocked at once, whoever stands<br/>there hops clear, walking blocked 0.5 s later"]
```

Team rewards (`ObjectiveRewards.PayTeam`) go to every hero on the team, dead or alive, wherever they are. Every objective taken is recorded for the match history (`ObjectiveEvents`).
