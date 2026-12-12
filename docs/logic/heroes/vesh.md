# Vesh, the Chronomancer

A mage whose spells strike twice: every hit echoes a moment later.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/EchoPassive.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 570 | 27 | 5.5 | 1.1 | 6.5 | 400 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +5% | +5% | -10% | +25% | -5% | +10% |

**Base damage type: Lightning** (the hero's highest resistance). Adaptive spells deal Lightning damage. Hits of Nature on Vesh deal 10% more, hits of Physical 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Chrono Bolt | A bolt that explodes on the first enemy; a hit winds your other cooldowns forward. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Rewind | Instantly resets the cooldowns of Q, W and E. |
| B | Time Stop | Mark an area: after a moment, time stops for every enemy inside. |
| C | Thunderstrike (shared) | Lightning hammers an area after a moment, stunning everything in it. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Echo

1.5 s after one of Vesh's spells hits, an echo hits the same target again for 30% of that hit's damage, with the same damage type. Echoes are plain damage: no slows, stuns, type effects or mod riders, and they don't echo again.

```mermaid
flowchart TD
    A["Vesh's spell hits an enemy<br/>(sweeps and arcs too)"] --> B["Echo = 30% of the hit's damage,<br/>same damage type"]
    B --> W["Wait 1.5 s"]
    W --> C{"Target still alive<br/>and targetable?"}
    C -- no --> X(["No echo"])
    C -- yes --> D(["The echo hits it<br/>(damage only: no effects, no new echo)"])
```

## Ascension

At level 6, Vesh picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Rewind"]
    A1["A1 · level 11<br/>Swift Rewind<br/>ult cooldown −15%<br/>Echo: echoes deal 10% more of the damage"]
    A2["A2 · level 11<br/>Swift Rewind<br/>ult cooldown −10%<br/>Quickened Mind: cooldowns 10% shorter"]
    A3["A3 · level 16<br/>Ever-Ready Rewind<br/>ult cooldown −20%<br/>Echo: echoes come 0.5 s sooner"]
    A4["A4 · level 16<br/>Ever-Ready Rewind<br/>ult cooldown −15%<br/>Quickened Mind: cooldowns 15% shorter"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Time Stop"]
    B1["B1 · level 11<br/>Crushing Time Stop<br/>stuns +0.25 s<br/>Echo: echoes deal 10% more of the damage"]
    B2["B2 · level 11<br/>Wide Time Stop<br/>ult radius +20%<br/>Quickened Mind: cooldowns 10% shorter"]
    B3["B3 · level 16<br/>Paralyzing Time Stop<br/>stuns +0.5 s<br/>Echo: echoes come 0.5 s sooner"]
    B4["B4 · level 16<br/>Ever-Ready Time Stop<br/>ult cooldown −20%<br/>Quickened Mind: cooldowns 15% shorter"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Thunderstrike"]
    C1["C1 · level 11<br/>Crushing Thunderstrike<br/>stuns +0.25 s<br/>Echo: echoes deal 10% more of the damage"]
    C2["C2 · level 11<br/>Empowered Thunderstrike<br/>ult damage +20%<br/>Quickened Mind: cooldowns 10% shorter"]
    C3["C3 · level 16<br/>Sweeping Thunderstrike<br/>ult radius +25%<br/>Echo: echoes come 0.5 s sooner"]
    C4["C4 · level 16<br/>Mighty Thunderstrike<br/>ult damage +30%<br/>Quickened Mind: cooldowns 15% shorter"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
