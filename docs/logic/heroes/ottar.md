# Ottar, the Snarewright

A ranged trapper who guards brush, chokepoints and retreat paths with hidden traps.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Walls.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/SnareMasteryPassive.cs`, `Abilities/Trap.cs`, `Abilities/TrapSpell.cs`, `Abilities/WorldLook.cs` (Trap), `Statuses/Mark.cs`, `Statuses/Affliction.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 580 | 30 | 6 | 1.1 | 6.5 | 320 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -5% | -15% | +25% | +5% | 0% | +10% |

**Base damage type: Nature** (the hero's highest resistance). Adaptive spells deal Nature damage. Hits of Frost on Ottar deal 10% more, hits of Lightning 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Briar Trap | Places a hidden trap up to 7 m away. It arms after 1 s and lasts 60 s; the first enemy hero or monster to step on it is rooted 1.25 s and takes damage over 2 s. Up to 3 at once; a fourth removes the oldest. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Killing Field | 6 armed Briar traps round a spot (5 m) up to 9 m away, lasting 10 s; they don't count against the 3. |
| B | Deadfall | One big hidden trap (one at a time, 60 s). When an enemy hero steps on it, everything within 2.5 m takes heavy damage and is stunned 1.5 s. |
| C | Overgrowth (shared) | Roots burst out of the ground in a wide area, holding everything in it in place. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Snare Mastery

An enemy caught by his traps is revealed to his team (`Mark`) for 4 s and takes 15% more damage from him for that time (an outgoing damage modifier).

```mermaid
flowchart TD
    A["A trap of Ottar's catches an enemy"] --> B(["Mark: his team sees it for 4 s"])
    A --> C["Remember: caught until now + 4 s"]
    D["Ottar deals damage to it"] --> E{"Still caught?"}
    E -- yes --> F(["15% more"])
    E -- no --> G(["Normal damage"])
```

## Traps

A `Trap` exists only where the game runs (offline, or on the game server). Clients see it as a `WorldLook` Trap: his team always, enemies only with a hero of theirs within 1.5 m. Bots never see traps, so they walk into them like players who didn't spot them. Creeps never set them off.

```mermaid
flowchart TD
    A["Trap placed"] --> B{"Armed?<br/>(1 s; Killing Field at once)"}
    B -- not yet --> B
    B -- yes --> C{"An enemy hero (Briar: or monster)<br/>within 0.6 m of its edge?"}
    C -- no, time left --> C
    C -- time up --> X(["Gone"])
    C -- yes --> D{"Kind"}
    D -- Briar --> E(["Root 1.25 s, damage over 2 s,<br/>Snare Mastery"])
    D -- Deadfall --> F(["Damage + 1.5 s stun to every enemy<br/>within 2.5 m; Snare Mastery on heroes"])
```

## Ascension

At level 6, Ottar picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Killing Field"]
    A1["A1 · level 11<br/>Honed Killing Field<br/>+2 traps<br/>Snare Mastery: reveal lasts 6 s"]
    A2["A2 · level 11<br/>Swift Killing Field<br/>ult cooldown −15%<br/>Briar Trap: 4 at once"]
    A3["A3 · level 16<br/>Endless Killing Field<br/>ult lasts +5 s<br/>Snare Mastery: 25% more damage"]
    A4["A4 · level 16<br/>Ever-Ready Killing Field<br/>ult cooldown −25%<br/>Briar Traps arm at once"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Deadfall"]
    B1["B1 · level 11<br/>Wide Deadfall<br/>ult radius +20%<br/>Snare Mastery: reveal lasts 6 s"]
    B2["B2 · level 11<br/>Swift Deadfall<br/>ult cooldown −15%<br/>Briar Trap: 4 at once"]
    B3["B3 · level 16<br/>Paralyzing Deadfall<br/>ult stun +0.5 s<br/>Snare Mastery: 25% more damage"]
    B4["B4 · level 16<br/>Ever-Ready Deadfall<br/>ult cooldown −25%<br/>Briar Traps arm at once"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Overgrowth"]
    C1["C1 · level 11<br/>Crushing Overgrowth<br/>ult root +0.25 s<br/>Snare Mastery: reveal lasts 6 s"]
    C2["C2 · level 11<br/>Empowered Overgrowth<br/>ult damage +20%<br/>Briar Trap: 4 at once"]
    C3["C3 · level 16<br/>Sweeping Overgrowth<br/>ult radius +25%<br/>Snare Mastery: 25% more damage"]
    C4["C4 · level 16<br/>Mighty Overgrowth<br/>ult damage +30%<br/>Briar Traps arm at once"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
