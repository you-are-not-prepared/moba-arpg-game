# Dagna, the Ironclad

A melee tank who starts the fight: she charges in Unstoppable, and the stun that should stop her only makes her Unstoppable again.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/IronWillPassive.cs`, `Statuses/Unstoppable.cs`, `Statuses/CrowdControl.cs`, `Abilities/DashSpell.cs`, `Abilities/LeapSpell.cs`, `Abilities/BuffSpell.cs`, `Heroes/AttackRiders.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 720 | 31 | 1 | 0.95 | 6.5 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +5% | 0% | -5% | -15% | +25% | +10% |

**Base damage type: Physical** (the hero's highest resistance). Adaptive spells deal Physical damage. Hits of Lightning on Dagna deal 10% more, hits of Air 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Rampage | Charges 6 m in a straight line, Unstoppable. Enemies in the way are knocked 2 m aside and take damage; the first enemy hero reached takes the damage, is stunned 0.75 s, and she stops there. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Siege Breaker | Leaps up to 8 m, Unstoppable in the air, and slams down: damage and a 1 s stun to everything within 3 m. |
| B | Unstoppable Force | For 4-6 s she is Unstoppable, moves 20% faster, and her attacks push enemies 1.5 m away. |
| C | Whirlwind (shared) | Spin for a few seconds, hitting everything around you twice a second while moving faster. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Iron Will

When a stun, root or taunt on Dagna ends, she is Unstoppable for 2 s, at most once every 12 s. While Unstoppable she takes 10% less damage. Unstoppable itself (any source) blocks stuns, roots, slows, taunts, silences, hexes, fears, blinds, Chill, tethers, pushes and pulls, and ends the ones already on her.

```mermaid
flowchart TD
    A["Every frame: is Dagna stunned, rooted or taunted?"] --> B{"Was she last frame,<br/>and isn't now?"}
    B -- no --> X(["Nothing"])
    B -- yes --> C{"12 s since Iron Will<br/>last triggered?"}
    C -- no --> X
    C -- yes --> D["Unstoppable for 2 s<br/>(crowd control on her ends)"]
    D --> E(["Hits on her: 10% less<br/>while Unstoppable"])
```

## Ascension

At level 6, Dagna picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Siege Breaker"]
    A1["A1 · level 11<br/>Honed Siege Breaker<br/>+2 m leap<br/>Iron Will: lasts 1 s longer"]
    A2["A2 · level 11<br/>Swift Siege Breaker<br/>ult cooldown −15%<br/>Plate: +120 max health"]
    A3["A3 · level 16<br/>Paralyzing Siege Breaker<br/>ult stun +0.5 s<br/>Iron Will: ready every 8 s"]
    A4["A4 · level 16<br/>Ever-Ready Siege Breaker<br/>ult cooldown −25%<br/>Iron Will: 15% less damage while Unstoppable"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Unstoppable Force"]
    B1["B1 · level 11<br/>Lasting Unstoppable Force<br/>ult lasts +1 s<br/>Iron Will: lasts 1 s longer"]
    B2["B2 · level 11<br/>Swift Unstoppable Force<br/>ult cooldown −15%<br/>Plate: +120 max health"]
    B3["B3 · level 16<br/>Endless Unstoppable Force<br/>ult lasts +2 s<br/>Iron Will: ready every 8 s"]
    B4["B4 · level 16<br/>Ever-Ready Unstoppable Force<br/>ult cooldown −25%<br/>Iron Will: 15% less damage while Unstoppable"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Whirlwind"]
    C1["C1 · level 11<br/>Lasting Whirlwind<br/>ult lasts +1 s<br/>Iron Will: lasts 1 s longer"]
    C2["C2 · level 11<br/>Empowered Whirlwind<br/>ult damage +20%<br/>Plate: +120 max health"]
    C3["C3 · level 16<br/>Sweeping Whirlwind<br/>ult radius +25%<br/>Iron Will: ready every 8 s"]
    C4["C4 · level 16<br/>Mighty Whirlwind<br/>ult damage +30%<br/>Iron Will: 15% less damage while Unstoppable"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
