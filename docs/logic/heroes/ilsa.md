# Ilsa, the Frostwarden

A melee tank who chills everything she hits until it freezes solid, holding enemies in place for her team.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/PermafrostPassive.cs`, `Statuses/Chill.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 700 | 30 | 1 | 1 | 6.4 | 320 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -20% | +25% | +5% | 0 | -5% | +10% |

**Base damage type: Frost** (the hero's highest resistance). Adaptive spells deal Frost damage. Hits of Fire on Ilsa deal 10% more, hits of Nature 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Frozen Strike | A frozen sweep in front of you that adds 2 Chill to everything it hits. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Glacial Prison | Mark an area: after a moment, enemies inside are frozen, and the ice slows anyone in it for 3 s. |
| B | Avalanche | A wall of ice that rolls through everything in its path, stunning it and leaving it slowed. |
| C | Frost Nova (shared) | Ice bursts out all around you: heavy damage and 3 Chill to everything near you. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Permafrost

Ilsa's attacks and spell hits add Chill to enemies: each stack slows by 6% for 3 s, and every new stack refreshes the time. At 5 Chill the enemy freezes (a 1 s stun), then can't be chilled for 4 s. Structures can't be chilled.

```mermaid
flowchart TD
    A["Ilsa's attack hits: +1 Chill"] --> C
    S["Ilsa's spell hits: +1 Chill<br/>(once per 0.4 s per target)"] --> C
    F["Frozen Strike: 2 Chill in total<br/>Frost Nova: 3 Chill in total"] --> C
    C{"Target a structure, or<br/>immune after a freeze?"}
    C -- yes --> X(["No Chill"])
    C -- no --> D["Stacks go up, refreshed to 3 s"]
    D --> E{"5 stacks or more?<br/>(fewer with talents, at least 2)"}
    E -- no --> G(["Slowed 6% per stack for 3 s"])
    E -- yes --> H["Freeze: stunned 1 s<br/>(+ stun talents)"]
    H --> I(["Stacks reset, and it can't be<br/>chilled for the freeze + 4 s"])
```

## Ascension

At level 6, Ilsa picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Glacial Prison"]
    A1["A1 · level 11<br/>Crushing Glacial Prison<br/>stuns +0.25 s<br/>Permafrost: enemies freeze at 1 less Chill"]
    A2["A2 · level 11<br/>Wide Glacial Prison<br/>ult radius +20%<br/>Deep Freeze: freezes and stuns last 0.5 s longer"]
    A3["A3 · level 16<br/>Paralyzing Glacial Prison<br/>stuns +0.5 s<br/>Glacier: +250 max health"]
    A4["A4 · level 16<br/>Ever-Ready Glacial Prison<br/>ult cooldown −20%<br/>Permafrost: enemies freeze at 1 less Chill"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Avalanche"]
    B1["B1 · level 11<br/>Crushing Avalanche<br/>stuns +0.25 s<br/>Permafrost: enemies freeze at 1 less Chill"]
    B2["B2 · level 11<br/>Empowered Avalanche<br/>ult damage +20%<br/>Deep Freeze: freezes and stuns last 0.5 s longer"]
    B3["B3 · level 16<br/>Paralyzing Avalanche<br/>stuns +0.5 s<br/>Glacier: +250 max health"]
    B4["B4 · level 16<br/>Mighty Avalanche<br/>ult damage +30%<br/>Permafrost: enemies freeze at 1 less Chill"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Frost Nova"]
    C1["C1 · level 11<br/>Wide Frost Nova<br/>ult radius +20%<br/>Permafrost: enemies freeze at 1 less Chill"]
    C2["C2 · level 11<br/>Empowered Frost Nova<br/>ult damage +20%<br/>Deep Freeze: freezes and stuns last 0.5 s longer"]
    C3["C3 · level 16<br/>Sweeping Frost Nova<br/>ult radius +25%<br/>Glacier: +250 max health"]
    C4["C4 · level 16<br/>Mighty Frost Nova<br/>ult damage +30%<br/>Permafrost: enemies freeze at 1 less Chill"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
