# Oren, the Ember Duelist

A melee bruiser who dives onto a target, sticks to it, and burns hotter the longer the fight lasts.

**Source files:** `Assets/_Project/Editor/GameBuilder.cs` (hero spec), `GameBuilder.Ascension.cs` (ascension tree), `GameBuilder.Kits.cs` (spells); in `Assets/_Project/Scripts/`: `Heroes/KindledBlade.cs`, `Heroes/CauterizePassive.cs`, `Burning.cs`, `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 640 | 33 | 1 | 1.05 | 6.6 | 300 | Melee |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| +25% | -20% | -5% | +5% | +10% | -10% |

**Base damage type: Fire** (the hero's highest resistance). Adaptive spells deal Fire damage. Hits of Air on Oren deal 10% more, hits of Frost 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Searing Strike | A burning sweep in front of you. Hitting anything stokes 2 Heat. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Blazing Leap | Leap to a point, burning enemies where you land. Your attacks burn for 5 s afterwards. |
| B | Phoenix Form | For a few seconds: more attack speed and movement speed, and every attack builds 2 Heat. |
| C | Inferno (shared) | Become a blaze for a few seconds, burning everything around you twice a second. |

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Kindled Blade

Each attack builds Heat, up to 5, each stack giving +3% attack speed. With 5 Heat, the next attack bursts: 50 Fire damage to every enemy within 2.5 m of the target, plus a burn for half that over 3 s, and Heat starts over. Heat runs out 3 s after his last attack. Cauterize: the burns Oren deals heal him for 40% of their damage.

```mermaid
flowchart TD
    A["Oren's attack hits"] --> B{"Heat = 5?"}
    B -- no --> C["Heat +1<br/>(+2 in Phoenix Form)<br/>+3% attack speed per Heat"]
    B -- yes --> D["Burst: 50 Fire damage to every enemy<br/>within 2.5 m of the target"]
    D --> E["Each one burns for 25 over 3 s"]
    E --> F["Heat back to 0"]
    S["Searing Strike hits"] --> S1["Heat +2"]
    T["3 s without attacking, or Oren dies"] --> F
    E -.-> G(["Cauterize: Oren heals 40%<br/>of the damage his burns deal"])
```

## Ascension

At level 6, Oren picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Blazing Leap"]
    A1["A1 · level 11<br/>Empowered Blazing Leap<br/>ult damage +20%<br/>Cauterize: burns heal 15% more of their damage"]
    A2["A2 · level 11<br/>Lasting Blazing Leap<br/>ult lasts +2 s<br/>Stoked: +10% attack speed"]
    A3["A3 · level 16<br/>Mighty Blazing Leap<br/>ult damage +30%<br/>Kindled Blade: Heat bursts deal +50 damage"]
    A4["A4 · level 16<br/>Ever-Ready Blazing Leap<br/>ult cooldown −25%<br/>Cauterize: burns heal 25% more of their damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Phoenix Form"]
    B1["B1 · level 11<br/>Lasting Phoenix Form<br/>ult lasts +1 s<br/>Cauterize: burns heal 15% more of their damage"]
    B2["B2 · level 11<br/>Swift Phoenix Form<br/>ult cooldown −15%<br/>Stoked: +10% attack speed"]
    B3["B3 · level 16<br/>Endless Phoenix Form<br/>ult lasts +2 s<br/>Kindled Blade: Heat bursts deal +50 damage"]
    B4["B4 · level 16<br/>Ever-Ready Phoenix Form<br/>ult cooldown −25%<br/>Cauterize: burns heal 25% more of their damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Inferno"]
    C1["C1 · level 11<br/>Lasting Inferno<br/>ult lasts +1 s<br/>Cauterize: burns heal 15% more of their damage"]
    C2["C2 · level 11<br/>Empowered Inferno<br/>ult damage +20%<br/>Stoked: +10% attack speed"]
    C3["C3 · level 16<br/>Sweeping Inferno<br/>ult radius +25%<br/>Kindled Blade: Heat bursts deal +50 damage"]
    C4["C4 · level 16<br/>Mighty Inferno<br/>ult damage +30%<br/>Cauterize: burns heal 25% more of their damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
