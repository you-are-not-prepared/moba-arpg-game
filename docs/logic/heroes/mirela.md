# Mirela, the Rimeshaper

A ranged mage who reshapes the battlefield with walls of ice that block walking for both teams.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Walls.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/ColdFrontPassive.cs`, `Abilities/IceWall.cs`, `Abilities/IceWallSpell.cs`, `Abilities/WorldLook.cs` (Wall, SlidingWall), `Abilities/SpellHit.cs` (`Deal`), `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 560 | 26 | 5.5 | 1.0 | 6.4 | 400 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -15% | +25% | +5% | +5% | -5% | +10% |

**Base damage type: Frost** (the hero's highest resistance). Adaptive spells deal Frost damage. Hits of Fire on Mirela deal 10% more, hits of Nature 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Ice Wall | Raises a 6 m wall of ice across her aim, up to 8 m away, for 2.5-3.5 s. It blocks walking for both teams; attacks, spells, sight, dashes and leaps pass over it. Units where it rises are moved to the nearer side; enemies there take damage. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Frozen Ring | A ring of ice (4 m radius, 12 wall pieces) rises round a spot up to 9 m away for 3 s; enemies inside take damage, and nobody walks in or out. |
| B | Glacier | A 12 m wall rises just in front of her and slides 8 m forward over 2 s, pushing everything before it; each enemy it pushes takes damage once. |
| C | Blizzard (shared) | A blizzard rages over a wide area for a few seconds, hurting and slowing everything in it. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Cold Front

Enemies within 1.5 m of her ice (any wall or ring piece of hers) are slowed 20% (checked 5 times a second) and take 10% more from her spell hits (`ColdFrontPassive.SpellMultiplier`, applied in `SpellHit.Deal`).

```mermaid
flowchart TD
    A["Every 0.2 s: each enemy unit"] --> B{"Within 1.5 m of<br/>one of Mirela's walls?"}
    B -- no --> X(["Nothing"])
    B -- yes --> C(["Slowed 20% for 0.4 s"])
    D["Mirela's spell hits an enemy"] --> E{"Within 1.5 m<br/>of her ice?"}
    E -- yes --> F(["10% more damage"])
    E -- no --> G(["Normal damage"])
```

## Ice walls

An `IceWall` exists only where the game runs (offline, or on the game server): a carving `NavMeshObstacle` the length of the wall and 0.8 m thick. Clients see it as a `WorldLook` Wall (Glacier: a SlidingWall that moves at the same speed). Walls block walking only: bots and creeps re-path round them.

```mermaid
flowchart TD
    A["A wall rises from a to b"] --> B["Carve the NavMesh<br/>(both teams)"]
    A --> C["Every unit on the wall's footprint<br/>moves to the nearer side<br/>(even Unstoppable: it's terrain)"]
    C --> D(["Enemies there take the damage"])
    B --> E{"Glacier?"}
    E -- yes --> F["Each frame: slide forward,<br/>move units in front along,<br/>damage each enemy once"]
    E -- no --> G(["Stands until its time is up"])
    F --> G
```

## Ascension

At level 6, Mirela picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Frozen Ring"]
    A1["A1 · level 11<br/>Wide Frozen Ring<br/>ult radius +25%<br/>Cold Front: slows 30%"]
    A2["A2 · level 11<br/>Swift Frozen Ring<br/>ult cooldown −15%<br/>Ice Wall: 9 m long"]
    A3["A3 · level 16<br/>Endless Frozen Ring<br/>ult lasts +1 s<br/>Cold Front: 20% more spell damage"]
    A4["A4 · level 16<br/>Ever-Ready Frozen Ring<br/>ult cooldown −25%<br/>Ice Wall: 2 s shorter cooldown"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Glacier"]
    B1["B1 · level 11<br/>Honed Glacier<br/>+4 m long<br/>Cold Front: slows 30%"]
    B2["B2 · level 11<br/>Swift Glacier<br/>ult cooldown −15%<br/>Ice Wall: 9 m long"]
    B3["B3 · level 16<br/>Mighty Glacier<br/>ult damage +30%<br/>Cold Front: 20% more spell damage"]
    B4["B4 · level 16<br/>Ever-Ready Glacier<br/>ult cooldown −25%<br/>Ice Wall: 2 s shorter cooldown"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Blizzard"]
    C1["C1 · level 11<br/>Lasting Blizzard<br/>ult lasts +1 s<br/>Cold Front: slows 30%"]
    C2["C2 · level 11<br/>Empowered Blizzard<br/>ult damage +20%<br/>Ice Wall: 9 m long"]
    C3["C3 · level 16<br/>Sweeping Blizzard<br/>ult radius +25%<br/>Cold Front: 20% more spell damage"]
    C4["C4 · level 16<br/>Mighty Blizzard<br/>ult damage +30%<br/>Ice Wall: 2 s shorter cooldown"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
