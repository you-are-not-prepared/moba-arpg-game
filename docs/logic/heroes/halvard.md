# Halvard, the Stormhammer

A melee diver who chains himself to his prey with lightning: if it can't get away in time, it's stunned.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/LiveWirePassive.cs`, `Statuses/Tether.cs`, `Abilities/StormHammerSpell.cs`, `Abilities/StormAnchorSpell.cs`, `Abilities/PulseZoneSpell.cs`, `Abilities/AbilityCaster.cs` (recast), `Heroes/AttackRiders.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 650 | 33 | 1 | 1.1 | 6.7 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| 0% | +5% | -15% | +25% | -5% | +10% |

**Base damage type: Lightning** (the hero's highest resistance). Adaptive spells deal Lightning damage. Hits of Nature on Halvard deal 10% more, hits of Physical 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Storm Hammer | Throws the hammer 8 m; the first enemy hit takes damage. If it hit something, casting again within 3 s (the recast) dashes him to it and strikes it again for 50%. The cooldown starts when the recast is used or runs out. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | High Voltage | For 6 s, Live Wire's tethers stun after 1.25 s instead of 2.5 s, and his attacks arc to 2 more enemies within 4 m for 50%. |
| B | Storm Anchor | Damage within 4 m; every enemy hero hit is tethered to the spot for 2 s. Those still within 7 m of it then are pulled 2 m toward it and stunned 1 s. |
| C | Stormbreak (shared) | New shared ultimate (Lightning, melee): damage and a 0.75 s stun within 3.5 m, then static on the ground for 3 s arcs to every enemy inside twice a second. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Live Wire

His spell hits on an enemy hero tether him to it for 2.5 s (one Live Wire tether at a time). If the hero stays within 6 m until then, it takes 40 + 5 per level Lightning damage and is stunned 0.75 s; if it gets further away, or is cleansed or becomes Unstoppable, the tether snaps. While a tether holds, he attacks 15% faster.

```mermaid
flowchart TD
    A["Halvard's spell hits an enemy hero"] --> B{"Target Unstoppable?"}
    B -- yes --> X(["No tether"])
    B -- no --> B2{"Already on his<br/>Live Wire tether?"}
    B2 -- yes --> X2(["Nothing: the timer keeps running"])
    B2 -- no --> C["Tether for 2.5 s<br/>(1.25 s during High Voltage);<br/>an older Live Wire tether ends"]
    C --> D{"Each frame: target within 6 m,<br/>both alive, not cleansed?"}
    D -- no --> S(["Snaps: nothing happens"])
    D -- yes --> E{"Time up?"}
    E -- no --> F["Halvard attacks 15% faster"] --> D
    E -- yes --> G(["40 + 5 per level Lightning damage<br/>and a 0.75 s stun"])
```

## Recast

Storm Hammer opens a **recast window** (`AbilityCaster.OpenRecast`): for 3 s the slot casts its second part instead, with no mana cost and as an instant cast, and the slot's cooldown waits until the window closes (used or timed out).

```mermaid
flowchart TD
    A["Cast Q: the hammer flies 8 m"] --> B{"Hits a unit<br/>(not a structure)?"}
    B -- no --> C(["Cooldown starts"])
    B -- yes --> D["Recast window: 3 s"]
    D --> E{"Q pressed again?"}
    E -- no, 3 s pass --> C
    E -- yes --> F{"Target alive and<br/>within 14 m?"}
    F -- yes --> G["Dash to it, strike for 50%"] --> C
    F -- no --> C
```

## Ascension

At level 6, Halvard picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · High Voltage"]
    A1["A1 · level 11<br/>Lasting High Voltage<br/>ult lasts +1.5 s<br/>Live Wire: tethers hold out to 8 m"]
    A2["A2 · level 11<br/>Swift High Voltage<br/>ult cooldown −15%<br/>Live Wire: stuns 0.25 s longer"]
    A3["A3 · level 16<br/>Perfected High Voltage<br/>+1 arc<br/>Live Wire: tethers stun after 2 s"]
    A4["A4 · level 16<br/>Ever-Ready High Voltage<br/>ult cooldown −25%<br/>Heavy hammer: +15 attack damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Storm Anchor"]
    B1["B1 · level 11<br/>Wide Storm Anchor<br/>ult radius +25%<br/>Live Wire: tethers hold out to 8 m"]
    B2["B2 · level 11<br/>Swift Storm Anchor<br/>ult cooldown −15%<br/>Live Wire: stuns 0.25 s longer"]
    B3["B3 · level 16<br/>Paralyzing Storm Anchor<br/>ult stun +0.5 s<br/>Live Wire: tethers stun after 2 s"]
    B4["B4 · level 16<br/>Ever-Ready Storm Anchor<br/>ult cooldown −25%<br/>Heavy hammer: +15 attack damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Stormbreak"]
    C1["C1 · level 11<br/>Crushing Stormbreak<br/>ult stun +0.25 s<br/>Live Wire: tethers hold out to 8 m"]
    C2["C2 · level 11<br/>Empowered Stormbreak<br/>ult damage +20%<br/>Live Wire: stuns 0.25 s longer"]
    C3["C3 · level 16<br/>Sweeping Stormbreak<br/>ult radius +25%<br/>Live Wire: tethers stun after 2 s"]
    C4["C4 · level 16<br/>Mighty Stormbreak<br/>ult damage +30%<br/>Heavy hammer: +15 attack damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
