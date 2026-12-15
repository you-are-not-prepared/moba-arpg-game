# Fen, the Wildheart

A melee shapeshifter: a tough Bear that slows, then a quick Wolf that bites, every time he casts.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Shapes.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/WildShapePassive.cs`, `Abilities/ShiftSpell.cs`, `Abilities/MeleeSpell.cs` (root), `Abilities/BuffSpell.cs` (marker, thorns), `Abilities/BrambleRingSpell.cs`, `Statuses/TimedBuff.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 660 | 33 | 1 | 1.1 | 6.6 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -10% | -15% | +25% | +10% | +5% | 0% |

**Base damage type: Nature** (the hero's highest resistance). Adaptive spells deal Nature damage. Hits of Frost on Fen deal 10% more, hits of Lightning 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Shift | Bear: Maul, a 2.5 m slam in front (30% slow for 1.5 s), then he becomes a Wolf. Wolf: Lunge Bite, a dash of up to 4 m and a bite (0.75 s root), then he becomes a Bear. 55-155 damage. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Primal Fury | For 8 s he is both forms at once (both bonuses, neither cost); Shift is free, has a 2 s cooldown and does both parts: Lunge Bite, then Maul where he lands. |
| B | Thornhide | For 5 s every enemy attack on him deals 25/35/45 Nature damage back to the attacker, and he heals for it. |
| C | Bramble Ring (shared) | A ring of thorns (4 m) round him for 4 s: an enemy that crosses it, in or out, takes 80/120/160 and is rooted 1 s, once each. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Wild Shape

He is a Bear (15% less damage taken, heals 1% of max health a second, 10% slower) or a Wolf (25% faster attacks, 10% faster, 10% more damage taken). He starts as a Bear; Shift changes form after each cast, at most once every 4 s. The form is a kept-up timed buff (refreshed twice a second); clients get the form in the hero bits for the look (a bigger Bear, a smaller Wolf).

```mermaid
flowchart TD
    A["Shift cast"] --> B{"Changed form<br/>in the last 4 s?"}
    B -- yes --> C(["Stays in this form"])
    B -- no --> D(["Other form"])
    E["Twice a second"] --> F{"Primal Fury?"}
    F -- yes --> G(["Both: −15% damage taken, regen,<br/>+25% attack speed, +10% speed"])
    F -- no --> H{"Form"}
    H -- Bear --> I(["−15% damage taken, 1% regen,<br/>10% slower"])
    H -- Wolf --> J(["+25% attack speed, +10% speed,<br/>+10% damage taken"])
```

## Bramble Ring

A new shared ultimate for Nature, melee heroes. Ten times a second it checks which side of the ring each enemy is on; one that is on the other side than last time crossed it, and is hit once.

```mermaid
flowchart TD
    A["Every 0.1 s, each enemy<br/>not hit yet"] --> B{"Inside the ring now?"}
    B --> C{"Same side as<br/>last check?"}
    C -- yes, or first check --> X(["Nothing"])
    C -- no --> D(["Damage + 1 s root;<br/>never again from this ring"])
```

## Ascension

At level 6, Fen picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Primal Fury"]
    A1["A1 · level 11<br/>Lasting Primal Fury<br/>ult lasts +2 s<br/>Bear: 20% less damage taken"]
    A2["A2 · level 11<br/>Swift Primal Fury<br/>ult cooldown −15%<br/>Wolf: 35% faster attacks"]
    A3["A3 · level 16<br/>Endless Primal Fury<br/>ult lasts +3 s<br/>Change form again after 2 s"]
    A4["A4 · level 16<br/>Ever-Ready Primal Fury<br/>ult cooldown −25%<br/>Thick hide: +150 max health"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Thornhide"]
    B1["B1 · level 11<br/>Lasting Thornhide<br/>ult lasts +1 s<br/>Bear: 20% less damage taken"]
    B2["B2 · level 11<br/>Empowered Thornhide<br/>thorns +30%<br/>Wolf: 35% faster attacks"]
    B3["B3 · level 16<br/>Endless Thornhide<br/>ult lasts +2 s<br/>Change form again after 2 s"]
    B4["B4 · level 16<br/>Mighty Thornhide<br/>thorns +50%<br/>Thick hide: +150 max health"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Bramble Ring"]
    C1["C1 · level 11<br/>Crushing Bramble Ring<br/>root +0.25 s<br/>Bear: 20% less damage taken"]
    C2["C2 · level 11<br/>Empowered Bramble Ring<br/>ult damage +20%<br/>Wolf: 35% faster attacks"]
    C3["C3 · level 16<br/>Sweeping Bramble Ring<br/>ult radius +25%<br/>Change form again after 2 s"]
    C4["C4 · level 16<br/>Mighty Bramble Ring<br/>ult damage +30%<br/>Thick hide: +150 max health"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
