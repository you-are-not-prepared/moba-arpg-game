# Eira, the Frostblade

A melee duelist who dashes in, trades, and snaps back to her afterimage before the enemy can answer.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/ColdSteelPassive.cs`, `Abilities/DashSpell.cs`, `Abilities/ShatterpointSpell.cs`, `Abilities/WorldLook.cs` (afterimage), `Abilities/AbilityCaster.cs` (recast), `Heroes/AttackRiders.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 610 | 35 | 1 | 1.2 | 6.7 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -15% | +25% | +5% | 0% | +5% | -5% |

**Base damage type: Frost** (the hero's highest resistance). Adaptive spells deal Frost damage. Hits of Fire on Eira deal 10% more, hits of Nature 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Frostcut | Dashes 5 m through enemies: each one passed takes damage and is slowed 25% for 1.5 s. She leaves an afterimage where she started; casting again within 3 s snaps her back to it, and enemies within 2 m of it take 50% of the damage. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Shatterpoint | Lunges onto an enemy hero within 6 m and cuts it 3 times over 0.6 s; each cut deals 30% more to a slowed target. She leaves an afterimage and can snap back within 3 s. |
| B | Deep Winter | For 6 s she attacks 30% faster, every attack slows 20%, and every 3rd attack also hits everything within 2.5 m of her. |
| C | Frost Nova (shared) | Ice bursts out all around you: heavy damage and a 35% slow (3 Chill from heroes with Permafrost). |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Cold Steel

Her attacks on a slowed enemy deal 15% more (as extra damage of her type when the attack lands) and make the slow last 0.5 s longer.

```mermaid
flowchart TD
    A["Eira's attack lands"] --> B{"Target slowed?"}
    B -- no --> X(["Normal hit"])
    B -- yes --> C["+15% of the attack as Frost damage"]
    C --> D(["The slow lasts 0.5 s longer"])
```

## Afterimage

Frostcut and Shatterpoint leave an **afterimage** (a pale copy of her body, seen by both teams) and open a recast window as long as it lasts. The recast moves her back to it at once (`DashSpell.SnapTo`).

## Ascension

At level 6, Eira picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Shatterpoint"]
    A1["A1 · level 11<br/>Honed Shatterpoint<br/>+1 cut<br/>Cold Steel: 25% more on slowed enemies"]
    A2["A2 · level 11<br/>Swift Shatterpoint<br/>ult cooldown −15%<br/>Quick blade: +10% attack speed"]
    A3["A3 · level 16<br/>Mighty Shatterpoint<br/>ult damage +30%<br/>Afterimages last 5 s"]
    A4["A4 · level 16<br/>Ever-Ready Shatterpoint<br/>ult cooldown −25%<br/>Keen edge: +15 attack damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Deep Winter"]
    B1["B1 · level 11<br/>Lasting Deep Winter<br/>ult lasts +1.5 s<br/>Cold Steel: 25% more on slowed enemies"]
    B2["B2 · level 11<br/>Swift Deep Winter<br/>ult cooldown −15%<br/>Quick blade: +10% attack speed"]
    B3["B3 · level 16<br/>Endless Deep Winter<br/>ult lasts +2 s<br/>Afterimages last 5 s"]
    B4["B4 · level 16<br/>Perfected Deep Winter<br/>every 2nd attack cuts around her<br/>Keen edge: +15 attack damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Frost Nova"]
    C1["C1 · level 11<br/>Wide Frost Nova<br/>ult radius +20%<br/>Cold Steel: 25% more on slowed enemies"]
    C2["C2 · level 11<br/>Empowered Frost Nova<br/>ult damage +20%<br/>Quick blade: +10% attack speed"]
    C3["C3 · level 16<br/>Sweeping Frost Nova<br/>ult radius +25%<br/>Afterimages last 5 s"]
    C4["C4 · level 16<br/>Mighty Frost Nova<br/>ult damage +30%<br/>Keen edge: +15 attack damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
