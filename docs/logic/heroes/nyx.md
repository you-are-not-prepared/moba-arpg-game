# Nyx, the Stalker

A melee assassin who waits unseen, then strikes out of the fog with a silencing ambush.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/AmbushPassive.cs`, `Heroes/AmbushDim.cs`, `Vision.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 590 | 36 | 1 | 1.2 | 6.8 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| 0 | -5% | +10% | -10% | +25% | +10% |

**Base damage type: Physical** (the hero's highest resistance). Adaptive spells deal Physical damage. Hits of Lightning on Nyx deal 10% more, hits of Air 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Pounce | Leaps onto a spot and rakes everything where you land. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Bloodrush | For 7 s: 60% more movement speed and 20% more attack speed. Killing an enemy hero refreshes the duration. |
| B | Shadow Execute | Dash onto your prey and cut into it: the more health it has lost, the harder it hits. |
| C | Whirlwind (shared) | Spin for a few seconds, hitting everything around you twice a second while moving faster. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Ambush

When no enemy has seen Nyx for 2 s (fog, brush, stealth), her next attack or spell hit deals 35% more and silences the target for 1 s. Once ready, it stays ready for 1 s after an enemy sees her, so attacking or pouncing out of brush still counts.

```mermaid
flowchart TD
    U["Every 0.1 s: can the enemy team see Nyx?"] --> V{"Unseen for 2 s?"}
    V -- yes --> R["Ambush ready<br/>(stays ready 1 s after she's seen)"]
    V -- no --> U
    R --> H{"Her attack lands or her spell hits an enemy"}
    H --> B["Extra hit: 35% of that hit,<br/>same damage type"]
    B --> S["Silence the target for 1 s"]
    S --> Z(["Ambush spent: the 2 s start over"])
```

## Ascension

At level 6, Nyx picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Bloodrush"]
    A1["A1 · level 11<br/>Lasting Bloodrush<br/>ult lasts +1.5 s<br/>Ambush: ready 0.5 s sooner"]
    A2["A2 · level 11<br/>Swift Bloodrush<br/>ult cooldown −15%<br/>Frenzy: +10% attack speed"]
    A3["A3 · level 16<br/>Endless Bloodrush<br/>ult lasts +2 s<br/>Ambush: silences 0.5 s longer"]
    A4["A4 · level 16<br/>Ever-Ready Bloodrush<br/>ult cooldown −25%<br/>Ambush: deals another 15% more"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Shadow Execute"]
    B1["B1 · level 11<br/>Empowered Shadow Execute<br/>ult damage +20%<br/>Ambush: ready 0.5 s sooner"]
    B2["B2 · level 11<br/>Swift Shadow Execute<br/>ult cooldown −15%<br/>Frenzy: +10% attack speed"]
    B3["B3 · level 16<br/>Mighty Shadow Execute<br/>ult damage +30%<br/>Ambush: silences 0.5 s longer"]
    B4["B4 · level 16<br/>Ever-Ready Shadow Execute<br/>ult cooldown −25%<br/>Ambush: deals another 15% more"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Whirlwind"]
    C1["C1 · level 11<br/>Lasting Whirlwind<br/>ult lasts +1 s<br/>Ambush: ready 0.5 s sooner"]
    C2["C2 · level 11<br/>Empowered Whirlwind<br/>ult damage +20%<br/>Frenzy: +10% attack speed"]
    C3["C3 · level 16<br/>Sweeping Whirlwind<br/>ult radius +25%<br/>Ambush: silences 0.5 s longer"]
    C4["C4 · level 16<br/>Mighty Whirlwind<br/>ult damage +30%<br/>Ambush: deals another 15% more"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
