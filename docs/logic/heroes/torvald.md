# Torvald, the Bulwark

A melee tank who shields his team: he takes part of every hit his allies take, and walls off enemy projectiles.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/BulwarkPassive.cs`, `Heroes/BulwarkRing.cs`, `Unit.cs (ApplyDamage)`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 740 | 30 | 1 | 0.95 | 6.3 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -10% | +10% | +5% | -10% | +25% | -5% |

**Base damage type: Physical** (the hero's highest resistance). Adaptive spells deal Physical damage. Hits of Lightning on Torvald deal 10% more, hits of Air 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Shield Bash | Slams the shield into everything in front of you, stunning them for a moment. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Aegis Wall | Raises a shield wall in front of you for 5 s that destroys every enemy projectile that touches it. |
| B | Unbreakable | For a few seconds you take far less damage and move a little faster. |
| C | Whirlwind (shared) | Spin for a few seconds, hitting everything around you twice a second while moving faster. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Bulwark

Allied heroes within 5 m of Torvald (edge to edge) take 15% less damage from enemies; Torvald takes that 15% instead, through his own resistances. A gold tether shows who he covered. See damage.md for where this sits in the damage steps.

```mermaid
flowchart TD
    A["An enemy hits one of Torvald's allied heroes"] --> B{"A living Torvald within 5 m<br/>of that ally? (the nearest one)"}
    B -- no --> X(["The ally takes the full hit"])
    B -- yes --> C["15% of the hit goes to Torvald"]
    C --> D["Torvald takes it through his own<br/>matchup and resistances<br/>(it isn't shared again)"]
    C --> E(["The ally takes the other 85%,<br/>through their own resistances"])
    D --> F(["Gold tether from Torvald to the ally"])
```

## Ascension

At level 6, Torvald picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Aegis Wall"]
    A1["A1 · level 11<br/>Lasting Aegis Wall<br/>ult lasts +1 s<br/>Bulwark: takes 5% more of allies' damage"]
    A2["A2 · level 11<br/>Swift Aegis Wall<br/>ult cooldown −15%<br/>Thick skin: +200 max health"]
    A3["A3 · level 16<br/>Endless Aegis Wall<br/>ult lasts +2 s<br/>Bulwark: covers allies 2 m further away"]
    A4["A4 · level 16<br/>Ever-Ready Aegis Wall<br/>ult cooldown −25%<br/>Stalwart: +20 max health per level"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Unbreakable"]
    B1["B1 · level 11<br/>Lasting Unbreakable<br/>ult lasts +1 s<br/>Bulwark: takes 5% more of allies' damage"]
    B2["B2 · level 11<br/>Swift Unbreakable<br/>ult cooldown −15%<br/>Thick skin: +200 max health"]
    B3["B3 · level 16<br/>Endless Unbreakable<br/>ult lasts +2 s<br/>Bulwark: covers allies 2 m further away"]
    B4["B4 · level 16<br/>Ever-Ready Unbreakable<br/>ult cooldown −25%<br/>Stalwart: +20 max health per level"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Whirlwind"]
    C1["C1 · level 11<br/>Lasting Whirlwind<br/>ult lasts +1 s<br/>Bulwark: takes 5% more of allies' damage"]
    C2["C2 · level 11<br/>Empowered Whirlwind<br/>ult damage +20%<br/>Thick skin: +200 max health"]
    C3["C3 · level 16<br/>Sweeping Whirlwind<br/>ult radius +25%<br/>Bulwark: covers allies 2 m further away"]
    C4["C4 · level 16<br/>Mighty Whirlwind<br/>ult damage +30%<br/>Stalwart: +20 max health per level"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
