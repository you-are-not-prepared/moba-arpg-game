# Sable, the Skyhunter

A ranged sniper who hits from far beyond attack range and is weak up close.

**Source files:** `Assets/_Project/Editor/GameBuilder.HeroesRound2Shapes.cs` (hero spec, spells, ascension tree); in `Assets/_Project/Scripts/`: `Heroes/SteadyAimPassive.cs`, `Abilities/LongDrawSpell.cs` (on the shared hold-to-charge base `Abilities/ChargedSpell.cs`, bar `Heroes/ChargeBar.cs`), `Abilities/HorizonShotSpell.cs`, `Abilities/UpdraftSpell.cs`, `HeroController.cs` (`ReleaseCast`), `Abilities/AbilityCaster.cs` (recast), `Match/HeroDefinition.cs` (`ApplyTo`), `Heroes/HeroAscension.cs`

## Kit

| Health | Attack damage | Attack range | Attacks per second | Move speed | Mana | Type |
|---|---|---|---|---|---|---|
| 550 | 32 | 6.5 | 1.0 | 6.5 | 300 | Ranged |

**Resistances** (less damage taken from that type; negative = more):

| Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|
| -5% | +5% | 0% | +10% | -15% | +25% |

**Base damage type: Air** (the hero's highest resistance). Adaptive spells deal Air damage. Hits of Physical on Sable deal 10% more, hits of Fire 10% less (see [damage.md](../damage.md)).

**Spells:** Q is the signature spell, W and E are spells bought in the shop, and R is the ultimate chosen at level 6.

| Slot | Spell | What it does |
|---|---|---|
| Q | Long Draw | Hold to draw (up to 1.5 s), release to fire at the cursor: 8-16 m and 40-100% of 120-300 damage with the draw. She is 40% slower while drawing. A full draw passes through creeps and the first hero; a second hero behind takes half. |

| Path | Ultimate (R) | What it does |
|---|---|---|
| A | Horizon Shot | Aims for 1.5 s (a line both teams see; she can't act), then a 30 m shot hits the first enemy hero for 200/300/400 plus 20% of its missing health. |
| B | Updraft | A gust lifts her 6 m back, away from where she aims; her next Long Draw within 4 s is fully drawn at once. |
| C | Cyclone (shared) | A cyclone tears through a wide area after a moment and leaves everything in it badly slowed. |

Long Draw and Horizon Shot have the `Channel` tag, so they take the channel mods (game#106): Nimble (she walks at 60% while aiming, and the draw slows her half as much), Quickdraw (30% faster draw and aim) and Focused (stuns don't break the draw or the aim; 15% less damage meanwhile).

"Shared" ultimates belong to every hero with the same damage type and range.

## Passive: Steady Aim

After standing still for 1 s, she gets +2 m attack range and 15% more attack damage until she moves (the attacker's numbers change while it lasts; on the game server only, clients see the result).

```mermaid
flowchart TD
    A["Every frame"] --> B{"Moved since last frame,<br/>or dead?"}
    B -- yes --> C(["Still time 0;<br/>bonus off"])
    B -- no --> D["Still time + frame"]
    D --> E{"Still for 1 s?"}
    E -- no --> X(["Nothing yet"])
    E -- yes --> F(["+2 m range, +15% attack damage"])
```

## Hold to charge

Long Draw is Instant: the key press casts it, which opens the slot's recast window for 4 s and slows her. When the key comes up, `HeroController.ReleaseCast` casts the slot again (the recast) at the ground under the cursor; on a game server a release that comes before the server's recast reaches the client waits up to 1 s for it. Bots release once the draw is 80% done, at a hero in reach.

```mermaid
flowchart TD
    A["Key down: Long Draw"] --> B{"Updraft marker?"}
    B -- yes --> C["Start as fully drawn"]
    B -- no --> D["Start drawing now"]
    C & D --> E["Recast open 4 s, 40% slower,<br/>draw bar under her"]
    E --> F{"Stunned or dead?"}
    F -- yes --> X(["Draw lost, recast closed"])
    F -- no --> G{"Key up?"}
    G -- no, under 4 s --> F
    G -- 4 s passed --> X
    G -- yes --> H["draw = held time / 1.5 s (max 1)"]
    H --> I["Line toward the cursor: 8-16 m,<br/>40-100% damage"]
    I --> J{"Full draw?"}
    J -- no --> K(["Hits the first enemy in the line"])
    J -- yes --> L(["Passes creeps and the first hero;<br/>a second hero takes half and stops it"])
```

## Ascension

At level 6, Sable picks a path, which puts its ultimate in R for the rest of the match. Levels 11 and 16 each offer the path's two talents; every talent upgrades the ultimate **and** the passive side of the kit. Every pick also raises the ultimate's rank (1, 2, 3).

```mermaid
flowchart LR
    L6["Level 6<br/>pick a path"]
    L6 --> A["A · Horizon Shot"]
    A1["A1 · level 11<br/>Empowered Horizon Shot<br/>ult damage +20%<br/>Steady Aim: +3 m range"]
    A2["A2 · level 11<br/>Swift Horizon Shot<br/>ult cooldown −15%<br/>Quick string: 10% more attack speed"]
    A3["A3 · level 16<br/>Perfected Horizon Shot<br/>aims in 1 s<br/>Steady Aim after 0.5 s"]
    A4["A4 · level 16<br/>Ever-Ready Horizon Shot<br/>ult cooldown −25%<br/>Heavy arrows: +15 attack damage"]
    A --> A1 & A2
    A1 & A2 --> A3 & A4
    L6 --> B["B · Updraft"]
    B1["B1 · level 11<br/>Honed Updraft<br/>+2 m<br/>Steady Aim: +3 m range"]
    B2["B2 · level 11<br/>Swift Updraft<br/>ult cooldown −15%<br/>Quick string: 10% more attack speed"]
    B3["B3 · level 16<br/>Perfected Updraft<br/>the drawn shot +20% damage<br/>Steady Aim after 0.5 s"]
    B4["B4 · level 16<br/>Ever-Ready Updraft<br/>ult cooldown −25%<br/>Heavy arrows: +15 attack damage"]
    B --> B1 & B2
    B1 & B2 --> B3 & B4
    L6 --> C["C · Cyclone"]
    C1["C1 · level 11<br/>Lasting Cyclone<br/>slow lasts +1 s<br/>Steady Aim: +3 m range"]
    C2["C2 · level 11<br/>Empowered Cyclone<br/>ult damage +20%<br/>Quick string: 10% more attack speed"]
    C3["C3 · level 16<br/>Sweeping Cyclone<br/>ult radius +25%<br/>Steady Aim after 0.5 s"]
    C4["C4 · level 16<br/>Mighty Cyclone<br/>ult damage +30%<br/>Heavy arrows: +15 attack damage"]
    C --> C1 & C2
    C1 & C2 --> C3 & C4
```

Talent bonuses stack with the hero's base numbers: percentages of the ultimate multiply (+20% damage = ×1.2), cooldown cuts multiply (−25% = ×0.75), seconds add.
