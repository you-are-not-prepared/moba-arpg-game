# Maela, the Grovekeeper

A support who heals her allies with every spell she lands, and can save one from death.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/SpellHitPassive.cs`, `Statuses/Blessing.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 600 | 27 | 5.5 | 1.1 | 6.5 | 420 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -15% | -5% | +25% | -10% | 0 | +10% |

**Base damage type: Nature** (the hero's highest resistance). Adaptive spells deal Nature damage. Hits of Frost on Maela deal 10% more, hits of Lightning 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Mending Seed | Heals an allied hero (or yourself). |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Sanctuary | Grow a grove for 6 s: allies inside heal and move faster, enemies inside are slowed. |
| B | Second Bloom | Blesses an allied hero (or yourself): a hit that would kill them leaves them at 1 health and heals them instead. |
| C | Overgrowth (shared) | Roots burst out of the ground in a wide area, holding everything in it in place. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Verdant Bond

Maela's spell hits heal the nearest allied hero within 8 m (edge to edge) for 15% of the damage dealt. She doesn't heal herself this way.

```mermaid
flowchart TD
    A["Maela's spell hits an enemy<br/>(sweeps and arcs too)"] --> B{"An allied hero (not Maela)<br/>alive within 8 m?"}
    B -- no --> X(["No heal"])
    B -- yes --> C(["The nearest one heals<br/>15% of the damage dealt"])
    D["Second Bloom (ult B) on an ally"] --> E{"A hit would kill them<br/>while blessed?"}
    E -- yes --> F(["They stay at 1 health and are healed<br/>(see the damage steps in damage.md)"])
```

## Ascension

At level 6, Maela picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Sanctuary"]
    A1["A1 · level 11<br/>Lasting Sanctuary<br/>ult lasts +1 s<br/>Verdant Bond: heals 5% more of the damage dealt"]
    A2["A2 · level 11<br/>Wide Sanctuary<br/>ult radius +20%<br/>Sap: +150 max mana"]
    A3["A3 · level 16<br/>Endless Sanctuary<br/>ult lasts +2 s<br/>Second Bloom: blessings last 2 s longer"]
    A4["A4 · level 16<br/>Ever-Ready Sanctuary<br/>ult cooldown −25%<br/>Wildgrowth: spells deal (and heal) 15% more"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Second Bloom"]
    B1["B1 · level 11<br/>Lasting Second Bloom<br/>ult lasts +1 s<br/>Verdant Bond: heals 5% more of the damage dealt"]
    B2["B2 · level 11<br/>Swift Second Bloom<br/>ult cooldown −15%<br/>Sap: +150 max mana"]
    B3["B3 · level 16<br/>Endless Second Bloom<br/>ult lasts +1 s<br/>Second Bloom: blessings last 2 s longer"]
    B4["B4 · level 16<br/>Ever-Ready Second Bloom<br/>ult cooldown −25%<br/>Wildgrowth: spells deal (and heal) 15% more"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Overgrowth"]
    C1["C1 · level 11<br/>Crushing Overgrowth<br/>stuns +0.25 s<br/>Verdant Bond: heals 5% more of the damage dealt"]
    C2["C2 · level 11<br/>Wide Overgrowth<br/>ult radius +20%<br/>Sap: +150 max mana"]
    C3["C3 · level 16<br/>Paralyzing Overgrowth<br/>stuns +0.5 s<br/>Second Bloom: blessings last 2 s longer"]
    C4["C4 · level 16<br/>Mighty Overgrowth<br/>ult damage +30%<br/>Wildgrowth: spells deal (and heal) 15% more"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
