# Brann, the Artificer

Artillery who gets more out of every item and every mod, and holds ground with turrets.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Items/Inventory.cs`, `Heroes/Turret.cs`, `Abilities/DeployTurretSpell.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 600 | 30 | 5.5 | 1.1 | 6.4 | 320 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +25% | -20% | 0 | +10% | +5% | -10% |

**Base damage type: Fire** (the hero's highest resistance). Adaptive spells deal Fire damage. Hits of Air on Brann deal 10% more, hits of Frost 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Deploy Turret | Places a turret that shoots the nearest enemy creep or hero for a few seconds. Enemies and towers can destroy it. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Overcharged Sockets | Passive once learned: Q, W and E each get a 4th mod socket. |
| B | Bombardment | Three charges blow up one after another in a line toward the point, setting everything alight. |
| C | Meteor (shared) | A meteor crashes down on a wide area after a second and leaves it burning. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Masterwork Gear

Items give Brann 10% more stats (his inventory's stat multiplier is 1.1). His kit is built around Deploy Turret: the diagram shows how a turret behaves, since the passive itself is a single number.

```mermaid
flowchart TD
    Q["Deploy Turret (Q)"] --> R{"Already as many turrets<br/>as he may have? (1, or 2 with a talent)"}
    R -- yes --> R1["The oldest one is removed"] --> P
    R -- no --> P["Turret placed for a few seconds"]
    P --> T["Shoots the nearest enemy creep or hero in range<br/>(never structures or jungle monsters)"]
    T --> E{"Time up or destroyed?<br/>(enemies and towers can hit it)"}
    E -- no --> T
    E -- yes --> G(["Gone"])
    T -.-> C["Its damage, kills and assists<br/>count for Brann"]
```

## Ascension

At level 6, Brann picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Overcharged Sockets"]
    A1["A1 · level 11<br/>Tuned Overcharged Sockets<br/>item stats +5%<br/>Deploy Turret: turrets last 3 s longer"]
    A2["A2 · level 11<br/>Tuned Overcharged Sockets<br/>item stats +5%<br/>Masterwork Gear: items give another 5% more"]
    A3["A3 · level 16<br/>Masterwork Overcharged Sockets<br/>item stats +10%<br/>Deploy Turret: a second turret can stand at once"]
    A4["A4 · level 16<br/>Masterwork Overcharged Sockets<br/>item stats +10%<br/>Deploy Turret: turrets deal 30% more damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Bombardment"]
    B1["B1 · level 11<br/>Empowered Bombardment<br/>ult damage +20%<br/>Deploy Turret: turrets last 3 s longer"]
    B2["B2 · level 11<br/>Wide Bombardment<br/>ult radius +20%<br/>Masterwork Gear: items give another 5% more"]
    B3["B3 · level 16<br/>Mighty Bombardment<br/>ult damage +30%<br/>Deploy Turret: a second turret can stand at once"]
    B4["B4 · level 16<br/>Ever-Ready Bombardment<br/>ult cooldown −25%<br/>Deploy Turret: turrets deal 30% more damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Meteor"]
    C1["C1 · level 11<br/>Wide Meteor<br/>ult radius +20%<br/>Deploy Turret: turrets last 3 s longer"]
    C2["C2 · level 11<br/>Empowered Meteor<br/>ult damage +20%<br/>Masterwork Gear: items give another 5% more"]
    C3["C3 · level 16<br/>Mighty Meteor<br/>ult damage +30%<br/>Deploy Turret: a second turret can stand at once"]
    C4["C4 · level 16<br/>Ever-Ready Meteor<br/>ult cooldown −25%<br/>Deploy Turret: turrets deal 30% more damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
