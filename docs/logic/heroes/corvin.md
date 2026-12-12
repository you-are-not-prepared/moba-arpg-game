# Corvin, the Stormcaller

A ranged caster wrapped in storm orbs, whose spells crackle with lightning: the more he casts, the more it strikes.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/StaticCharge.cs`, `Abilities/ProjectileSpell.cs`, `Abilities/SpellProjectile.cs`, `Abilities/OrbitingOrbs.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 550 | 27 | 6 | 1.1 | 6.5 | 380 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| 0 | -5% | -15% | +25% | -10% | +15% |

**Base damage type: Lightning** (the hero's highest resistance). Adaptive spells deal Lightning damage. Hits of Nature on Corvin deal 10% more, hits of Physical 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Storm Orbs | Orbs circle you for a few seconds; each hits the first enemy it touches, then is gone. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Thunderhead | A storm cloud follows you for 6 s, striking a nearby enemy every half second (heroes first). |
| B | Chain Storm | A bolt that bursts on the first enemy, then arcs from enemy to enemy up to five times. |
| C | Thunderstrike (shared) | Lightning hammers an area after a moment, stunning everything in it. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Static Charge

Every 4th spell Corvin casts is charged: its first hit jumps to 1 more enemy within 5 m for 50% of the damage. Only projectile spells and Storm Orbs carry the charge; every cast counts toward the next one.

```mermaid
flowchart TD
    A["Corvin casts a spell"] --> B{"The 4th cast?<br/>(3rd with the talent)"}
    B -- no --> X(["Normal cast; the count goes up"])
    B -- yes --> C{"A projectile spell<br/>or Storm Orbs?"}
    C -- no --> Y(["The charge is used up<br/>with no effect"])
    C -- yes --> D["Its first hit lands"]
    D --> E(["Jumps to the closest other enemy<br/>within 5 m for 50% of the damage"])
```

## Ascension

At level 6, Corvin picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Thunderhead"]
    A1["A1 · level 11<br/>Lasting Thunderhead<br/>ult lasts +1 s<br/>Storm Orbs: a 4th orb"]
    A2["A2 · level 11<br/>Empowered Thunderhead<br/>ult damage +20%<br/>Static Charge: charged one cast sooner"]
    A3["A3 · level 16<br/>Endless Thunderhead<br/>ult lasts +2 s<br/>Storm Orbs: orbs last 2 s longer"]
    A4["A4 · level 16<br/>Sweeping Thunderhead<br/>ult radius +25%<br/>Voltage: spells deal 15% more damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Chain Storm"]
    B1["B1 · level 11<br/>Empowered Chain Storm<br/>ult damage +20%<br/>Storm Orbs: a 4th orb"]
    B2["B2 · level 11<br/>Swift Chain Storm<br/>ult cooldown −15%<br/>Static Charge: charged one cast sooner"]
    B3["B3 · level 16<br/>Mighty Chain Storm<br/>ult damage +30%<br/>Storm Orbs: orbs last 2 s longer"]
    B4["B4 · level 16<br/>Ever-Ready Chain Storm<br/>ult cooldown −25%<br/>Voltage: spells deal 15% more damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Thunderstrike"]
    C1["C1 · level 11<br/>Crushing Thunderstrike<br/>stuns +0.25 s<br/>Storm Orbs: a 4th orb"]
    C2["C2 · level 11<br/>Empowered Thunderstrike<br/>ult damage +20%<br/>Static Charge: charged one cast sooner"]
    C3["C3 · level 16<br/>Sweeping Thunderstrike<br/>ult radius +25%<br/>Storm Orbs: orbs last 2 s longer"]
    C4["C4 · level 16<br/>Mighty Thunderstrike<br/>ult damage +30%<br/>Voltage: spells deal 15% more damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
