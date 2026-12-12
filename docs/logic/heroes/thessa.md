# Thessa, the Windrunner

A melee skirmisher who dashes through fights, faster with every spell she casts; her ultimate turns a fight into a spell storm.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/TailwindPassive.cs`, `Abilities/ChargeSpell.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 610 | 34 | 1 | 1.25 | 6.8 | 320 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -10% | +5% | +5% | +15% | -10% | +25% |

**Base damage type: Air** (the hero's highest resistance). Adaptive spells deal Air damage. Hits of Physical on Thessa deal 10% more, hits of Fire 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Gale Step | Dash through enemies, hitting everything you pass. Holds 2 charges, each recharging on its own. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Eye of the Storm | For a few seconds your spells cost no mana and their cooldowns are 50% shorter. |
| B | Gale Force | A huge wave of wind that cuts through everything in its path and slows it. |
| C | Tempest (shared) | Winds rage around you for a few seconds, hitting everything near you twice a second and slowing it. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Tailwind

Each spell Thessa casts gives her 25% more movement speed for 2 s; casting again refreshes it. Talents lengthen it and add attack speed while it lasts.

```mermaid
flowchart TD
    A["Thessa casts any spell"] --> B["Tailwind: +25% movement speed<br/>(+20% attack speed with the talent)"]
    B --> C["Timer set to 2 s<br/>(3 s with the talent)"]
    C --> D{"Another cast before it runs out?"}
    D -- yes --> C
    D -- no --> E(["Speed back to normal"])
```

## Ascension

At level 6, Thessa picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Eye of the Storm"]
    A1["A1 · level 11<br/>Lasting Eye of the Storm<br/>ult lasts +1 s<br/>Gale Step: a third charge"]
    A2["A2 · level 11<br/>Swift Eye of the Storm<br/>ult cooldown −15%<br/>Tailwind: lasts 1 s longer"]
    A3["A3 · level 16<br/>Endless Eye of the Storm<br/>ult lasts +2 s<br/>Tailwind: +20% attack speed while it lasts"]
    A4["A4 · level 16<br/>Ever-Ready Eye of the Storm<br/>ult cooldown −25%<br/>Second Wind: spells recharge 15% faster"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Gale Force"]
    B1["B1 · level 11<br/>Empowered Gale Force<br/>ult damage +20%<br/>Gale Step: a third charge"]
    B2["B2 · level 11<br/>Swift Gale Force<br/>ult cooldown −15%<br/>Tailwind: lasts 1 s longer"]
    B3["B3 · level 16<br/>Mighty Gale Force<br/>ult damage +30%<br/>Tailwind: +20% attack speed while it lasts"]
    B4["B4 · level 16<br/>Ever-Ready Gale Force<br/>ult cooldown −25%<br/>Second Wind: spells recharge 15% faster"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Tempest"]
    C1["C1 · level 11<br/>Lasting Tempest<br/>ult lasts +1 s<br/>Gale Step: a third charge"]
    C2["C2 · level 11<br/>Empowered Tempest<br/>ult damage +20%<br/>Tailwind: lasts 1 s longer"]
    C3["C3 · level 16<br/>Sweeping Tempest<br/>ult radius +25%<br/>Tailwind: +20% attack speed while it lasts"]
    C4["C4 · level 16<br/>Mighty Tempest<br/>ult damage +30%<br/>Second Wind: spells recharge 15% faster"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
