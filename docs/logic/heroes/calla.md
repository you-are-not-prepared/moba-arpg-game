# Calla, the Bloomcaller

A ranged support who keeps allies in the fight: she washes off crowd control and burns, and shields them.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/RenewalPassive.cs`, `Statuses/CrowdControl.cs` (cleanse), `Abilities/ShieldAllySpell.cs`, `Abilities/PulseZoneSpell.cs`, `Statuses/Shield.cs`, `Abilities/HealSpell.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 570 | 25 | 5.5 | 1.0 | 6.6 | 420 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -10% | -15% | +25% | 0% | +5% | +10% |

**Base damage type: Nature** (the hero's highest resistance). Adaptive spells deal Nature damage. Hits of Frost on Calla deal 10% more, hits of Lightning 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Purifying Bloom | Targets an allied hero within 7 m (or herself): cleanses them, then shields them for 2.5 s. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Garden of Dawn | A garden blooms round a spot up to 8 m away (5 m) for 5 s: allied heroes inside heal every second and are cleansed every second. |
| B | Petal Storm | Every allied hero within 10 m gets a shield for 4 s and moves 20% faster. |
| C | Overgrowth (shared) | Roots burst out of the ground in a wide area, holding everything in it in place. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Renewal

Her heals and shields on others are 15% stronger. An ally she cleanses also heals 4% of their max health for each effect removed. The **cleanse** (`CrowdControl.Cleanse`) removes stuns, roots, slows, taunts, silence, hex, fear, blind, Chill, tethers, burns, afflictions (bleeds, curses), weaken and wither; damage already dealt stays dealt.

```mermaid
flowchart TD
    A["Calla cleanses an ally"] --> B["Remove each of: stun, root, slow, taunt, silence,<br/>hex, fear, blind, Chill, tethers, burn,<br/>afflictions, weaken, wither"]
    B --> C(["Ally heals 4% max health<br/>per effect removed"])
    D["Calla heals or shields another hero"] --> E(["15% more"])
```

## Ascension

At level 6, Calla picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Garden of Dawn"]
    A1["A1 · level 11<br/>Wide Garden of Dawn<br/>ult radius +20%<br/>Renewal: heals and shields 25% stronger"]
    A2["A2 · level 11<br/>Swift Garden of Dawn<br/>ult cooldown −15%<br/>Deep roots: +100 max mana"]
    A3["A3 · level 16<br/>Endless Garden of Dawn<br/>ult lasts +2 s<br/>Purifying Bloom: reaches 10 m"]
    A4["A4 · level 16<br/>Ever-Ready Garden of Dawn<br/>ult cooldown −25%<br/>Purifying Bloom: 2 s shorter cooldown"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Petal Storm"]
    B1["B1 · level 11<br/>Empowered Petal Storm<br/>ult shield +25%<br/>Renewal: heals and shields 25% stronger"]
    B2["B2 · level 11<br/>Swift Petal Storm<br/>ult cooldown −15%<br/>Deep roots: +100 max mana"]
    B3["B3 · level 16<br/>Perfected Petal Storm<br/>+1.5 s speed<br/>Purifying Bloom: reaches 10 m"]
    B4["B4 · level 16<br/>Ever-Ready Petal Storm<br/>ult cooldown −25%<br/>Purifying Bloom: 2 s shorter cooldown"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Overgrowth"]
    C1["C1 · level 11<br/>Crushing Overgrowth<br/>ult root +0.25 s<br/>Renewal: heals and shields 25% stronger"]
    C2["C2 · level 11<br/>Empowered Overgrowth<br/>ult damage +20%<br/>Deep roots: +100 max mana"]
    C3["C3 · level 16<br/>Sweeping Overgrowth<br/>ult radius +25%<br/>Purifying Bloom: reaches 10 m"]
    C4["C4 · level 16<br/>Mighty Overgrowth<br/>ult damage +30%<br/>Purifying Bloom: 2 s shorter cooldown"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
