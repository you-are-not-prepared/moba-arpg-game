# Varga, the Pyromancer

A ranged mage who runs hot: every spell stokes her Fervor and her damage, until she burns out.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Shapes.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/BurnoutPassive.cs`, `Abilities/AbilityCaster.cs` (`UseFervor`), `Abilities/FlareSpell.cs`, `Abilities/SupernovaSpell.cs`, `Abilities/BuffSpell.cs` (marker), `Abilities/SpellHit.cs` (`Deal`), `UI/Hud.cs` (Fervor bar), `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 560 | 27 | 5.5 | 1.05 | 6.5 | Fervor 0-100 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +25% | -5% | +5% | +5% | -5% | -15% |

**Base damage type: Fire** (the hero's highest resistance). Adaptive spells deal Fire damage. Hits of Air on Varga deal 10% more, hits of Frost 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Flare | A fast fireball (9 m) that explodes on the first hit (2 m), 60-160 damage. At 60+ Fervor it also leaves the ground burning for 2 s. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Supernova | After 1 s, a blast round her (4 m) for 150/225/300, 1% more per point of Fervor; then her Fervor drops to 0 without burning out. |
| B | Wildfire | For 6 s she can't burn out and Burnout's bonus is doubled. If she's at 100 when it ends, she burns out. |
| C | Meteor (shared) | A meteor crashes down on a wide area after a second and leaves it burning. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Burnout

She has Fervor (0-100) instead of mana: `AbilityCaster` keeps it in the mana pool, nothing restores it, and casting adds half the spell's cost instead of paying it. After 1.5 s without casting it cools 10 a second. Each point is 0.3% more spell damage (`BurnoutPassive.SpellMultiplier`, in `SpellHit.Deal`). At 100 she burns out: no spells for 2.5 s (the cast block reads Silenced), 5% of her max health as Fire damage, and Fervor drops to 50. Clients get Fervor as the synced mana and the burned-out flag in the hero bits.

```mermaid
flowchart TD
    A["She casts a spell"] --> B["Fervor + half its cost"]
    B --> C{"Fervor 100?"}
    C -- no --> D(["Spell damage × (1 + 0.003 × Fervor)"])
    C -- yes --> E{"Wildfire?"}
    E -- yes --> F(["Held at 99.9"])
    E -- no --> G(["Burn out: no spells 2.5 s,<br/>5% max health as Fire,<br/>Fervor 50"])
    H["1.5 s without casting"] --> I(["Cools 10 a second"])
    J["Wildfire ends at 100"] --> G
```

## Ascension

At level 6, Varga picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Supernova"]
    A1["A1 · level 11<br/>Wide Supernova<br/>ult radius +25%<br/>Burnout: 0.4% per Fervor"]
    A2["A2 · level 11<br/>Swift Supernova<br/>ult cooldown −15%<br/>Fervor cools 30% faster"]
    A3["A3 · level 16<br/>Mighty Supernova<br/>ult damage +30%<br/>Burning out lasts 1.5 s"]
    A4["A4 · level 16<br/>Ever-Ready Supernova<br/>ult cooldown −25%<br/>Fireproof: +100 max health"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Wildfire"]
    B1["B1 · level 11<br/>Lasting Wildfire<br/>ult lasts +1.5 s<br/>Burnout: 0.4% per Fervor"]
    B2["B2 · level 11<br/>Swift Wildfire<br/>ult cooldown −15%<br/>Fervor cools 30% faster"]
    B3["B3 · level 16<br/>Endless Wildfire<br/>ult lasts +2 s<br/>Burning out lasts 1.5 s"]
    B4["B4 · level 16<br/>Ever-Ready Wildfire<br/>ult cooldown −25%<br/>Fireproof: +100 max health"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Meteor"]
    C1["C1 · level 11<br/>Wide Meteor<br/>ult radius +20%<br/>Burnout: 0.4% per Fervor"]
    C2["C2 · level 11<br/>Empowered Meteor<br/>ult damage +20%<br/>Fervor cools 30% faster"]
    C3["C3 · level 16<br/>Mighty Meteor<br/>ult damage +30%<br/>Burning out lasts 1.5 s"]
    C4["C4 · level 16<br/>Ever-Ready Meteor<br/>ult cooldown −25%<br/>Fireproof: +100 max health"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
