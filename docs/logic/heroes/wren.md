# Wren, the Wind Sage

A melee support who moves people: she pulls an ally out of a fight, or drags an enemy into hers.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Walls.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/StillMindPassive.cs`, `Statuses/CrowdControl.cs` (`Duration`), `Abilities/SwapSpell.cs`, `Abilities/ShieldAllySpell.cs`, `Abilities/PulseZoneSpell.cs` (push), `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 630 | 30 | 1 | 1.1 | 6.7 | 340 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +10% | 0% | +5% | -5% | -15% | +25% |

**Base damage type: Air** (the hero's highest resistance). Adaptive spells deal Air damage. Hits of Physical on Wren deal 10% more, hits of Fire 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Changing Winds | Swaps places with a hero within 7 m, ally or enemy, both at once (not with an Unstoppable enemy). An enemy takes damage and is slowed 30% for 1.5 s; an ally gets a shield for 3 s. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Second Wind | Allied heroes within 8 m heal 15/20/25% of their missing health and move 30% faster for 3 s. |
| B | Whirling Kick | Damage within 3 m; every enemy is pushed 3 m away and stunned 0.5 s where it lands. |
| C | Tempest (shared) | Winds rage around you for a few seconds, hitting everything near you twice a second and slowing it. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Still Mind

Crowd control on Wren and allied heroes within 6 m of her is 20% shorter: stuns, roots, slows, taunts, silence and Chill. Every one of those asks `CrowdControl.Duration` when it lands, which takes the strongest Still Mind nearby.

```mermaid
flowchart TD
    A["A stun, root, slow, taunt, silence,<br/>hex, fear, blind or Chill lands on a hero"] --> B{"Unstoppable?"}
    B -- yes --> X(["None"])
    B -- no --> C{"Wren on its team,<br/>alive, within 6 m (or it's her)?"}
    C -- no --> D(["Full length"])
    C -- yes --> E(["20% shorter"])
```

## Ascension

At level 6, Wren picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Second Wind"]
    A1["A1 · level 11<br/>Honed Second Wind<br/>+5% heal<br/>Still Mind: 30% shorter"]
    A2["A2 · level 11<br/>Swift Second Wind<br/>ult cooldown −15%<br/>Still Mind: reaches 9 m"]
    A3["A3 · level 16<br/>Perfected Second Wind<br/>+1.5 s speed<br/>Changing Winds: reaches 9 m"]
    A4["A4 · level 16<br/>Ever-Ready Second Wind<br/>ult cooldown −25%<br/>Light step: +150 max health"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Whirling Kick"]
    B1["B1 · level 11<br/>Honed Whirling Kick<br/>+1 m push<br/>Still Mind: 30% shorter"]
    B2["B2 · level 11<br/>Swift Whirling Kick<br/>ult cooldown −15%<br/>Still Mind: reaches 9 m"]
    B3["B3 · level 16<br/>Paralyzing Whirling Kick<br/>ult stun +0.25 s<br/>Changing Winds: reaches 9 m"]
    B4["B4 · level 16<br/>Ever-Ready Whirling Kick<br/>ult cooldown −25%<br/>Light step: +150 max health"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Tempest"]
    C1["C1 · level 11<br/>Lasting Tempest<br/>ult lasts +1 s<br/>Still Mind: 30% shorter"]
    C2["C2 · level 11<br/>Empowered Tempest<br/>ult damage +20%<br/>Still Mind: reaches 9 m"]
    C3["C3 · level 16<br/>Sweeping Tempest<br/>ult radius +25%<br/>Changing Winds: reaches 9 m"]
    C4["C4 · level 16<br/>Mighty Tempest<br/>ult damage +30%<br/>Light step: +150 max health"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
