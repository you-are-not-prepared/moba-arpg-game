# Kael, the Ranger

A marksman who marks his prey from long range, showing it to his team and hitting it harder.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/HuntersMarkPassive.cs`, `Statuses/Mark.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 560 | 32 | 6.5 | 1.25 | 6.6 | 300 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -5% | -5% | +15% | -10% | +25% | +5% |

**Base damage type: Physical** (the hero's highest resistance). Adaptive spells deal Physical damage. Hits of Lightning on Kael deal 10% more, hits of Air 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Piercing Shot | A long arrow that flies through every enemy in its path. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Skybreaker Arrow | A huge arrow across the map that pierces and stuns every enemy it passes, longer on a marked hero. |
| B | Hawk Eye | For a few seconds: more attack range and attack speed. |
| C | Arrow Storm (shared) | Arrows fall on a wide area: heavy damage and a slow. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Hunter's Mark

Every 3rd attack in a row on the same enemy hero, and every spell hit on an enemy hero, marks it for 4 s. Kael's team sees a marked hero through fog and brush (not through stealth), and it takes 12% more damage from Kael. Marking it again refreshes the time. (The Marking mod's reveal is not Hunter's Mark: it gives no +12% damage and no Skybreaker stun bonus; Kael's bonuses check `Mark.IsHuntedBy`.)

```mermaid
flowchart TD
    A["Kael's attack lands on an enemy hero"] --> B{"Same hero as<br/>his last attack?"}
    B -- no --> B1["Count starts over at 0"] --> C
    B -- yes --> C["Count +1"]
    C --> D{"Count = 3?"}
    D -- no --> X(["Nothing yet"])
    D -- yes --> M["Count back to 0"] --> MK
    S["Kael's spell hits an enemy hero<br/>(sweeps and arcs too)"] --> MK
    MK["Mark the hero for 4 s<br/>(or refresh the time)"] --> E(["While marked: Kael's team sees it through<br/>fog and brush, and Kael deals it +12% damage"])
```

## Ascension

At level 6, Kael picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Skybreaker Arrow"]
    A1["A1 · level 11<br/>Crushing Skybreaker Arrow<br/>stuns +0.5 s<br/>Hunter's Mark: marks last 2 s longer"]
    A2["A2 · level 11<br/>Empowered Skybreaker Arrow<br/>ult damage +20%<br/>Quick hands: +15% attack speed"]
    A3["A3 · level 16<br/>Mighty Skybreaker Arrow<br/>ult damage +30%<br/>Split Shot: +1 projectile on projectile spells"]
    A4["A4 · level 16<br/>Ever-Ready Skybreaker Arrow<br/>ult cooldown −25%<br/>Hunter's Mark: marked heroes take another 8% more"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Hawk Eye"]
    B1["B1 · level 11<br/>Lasting Hawk Eye<br/>ult lasts +1 s<br/>Hunter's Mark: marks last 2 s longer"]
    B2["B2 · level 11<br/>Swift Hawk Eye<br/>ult cooldown −15%<br/>Quick hands: +15% attack speed"]
    B3["B3 · level 16<br/>Endless Hawk Eye<br/>ult lasts +2 s<br/>Split Shot: +1 projectile on projectile spells"]
    B4["B4 · level 16<br/>Ever-Ready Hawk Eye<br/>ult cooldown −25%<br/>Hunter's Mark: marked heroes take another 8% more"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Arrow Storm"]
    C1["C1 · level 11<br/>Wide Arrow Storm<br/>ult radius +20%<br/>Hunter's Mark: marks last 2 s longer"]
    C2["C2 · level 11<br/>Empowered Arrow Storm<br/>ult damage +20%<br/>Quick hands: +15% attack speed"]
    C3["C3 · level 16<br/>Sweeping Arrow Storm<br/>ult radius +25%<br/>Split Shot: +1 projectile on projectile spells"]
    C4["C4 · level 16<br/>Mighty Arrow Storm<br/>ult damage +30%<br/>Hunter's Mark: marked heroes take another 8% more"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
