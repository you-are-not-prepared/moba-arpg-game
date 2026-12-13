# Mods

The 30 support mods bought in the shop and socketed into a spell slot. A mod changes the spell in its slot: its cost, its shape, its hits, or what happens after the cast. This page covers sockets, how mods add up, where each one acts, their numbers, and which spells each one fits. The spells are on [spells.md](spells.md).

**Source files:** `Assets/_Project/Editor/GameBuilder.Mods.cs` (the 30 mods and their numbers); in `Assets/_Project/Scripts/`: `Abilities/ModDefinition.cs` (`Supports`, `Apply`), `Abilities/SpellModifiers.cs`, `Abilities/AbilityCaster.cs` (sockets, `BuildModifiers`, `TryCast`, `AfterCast`), `Abilities/SpellHit.cs`, `Abilities/SpellProjectile.cs`

## Sockets

- Every slot (Q, W, E and R) has **3 sockets**. Brann's ultimate Overcharged Sockets gives Q, W and E a 4th once it's learned.
- Mods belong to the slot, not the spell: swapping the slot's spell keeps its mods.
- A socketed mod is **active** only while it fits the slot's current spell. A mod that doesn't fit stays in its socket and does nothing until a spell it fits is in the slot.
- Mods work on signature spells and ultimates the same way, by the same rules.

```mermaid
flowchart TD
    S["A mod in a socket"] --> N{"Is the socket within the slot's count?<br/>(3, or 4 with Overcharged Sockets)"}
    N -->|no| OFF["Inactive"]
    N -->|yes| T{"Does the spell have every tag<br/>the mod requires?"}
    T -->|no| OFF
    T -->|yes| X{"And none it excludes?<br/>(Sweep excludes Area)"}
    X -->|no| OFF
    X -->|yes| D{"Does the mod need a spell that deals damage,<br/>and the spell deals none?<br/>(buffs, shields, stealth, taunts)"}
    D -->|yes| OFF
    D -->|no| P{"Does it need a spell cast at a point,<br/>and the spell isn't? (Echo)"}
    P -->|yes| OFF
    P -->|no| H{"Does it act on direct hits,<br/>and the spell has none?<br/>(zones, auras, storm clouds)"}
    H -->|yes| OFF
    H -->|no| ON["Active"]
```

A mod acts on direct hits when it has a hit rider or a target bonus: Echo, Shockwave, Implosion, Brutal, Rupture, Sweep, Bloodthirst, Infused, Finisher, Opener, Duelist, Crippling, Concussive and Weakening.

## How mods add up

On every cast, `BuildModifiers` starts from the hero's own numbers, then applies each active mod in socket order:

- **From the hero first:** the passive's extra projectiles, the spell damage from items and talents, and in R the ascension's ultimate damage and area.
- **Multiplied:** damage and area size. Volley (×0.8) with Heavy Shot (×1.3) deals ×1.04.
- **Added up:** extra projectiles, forks, chain jumps, projectile speed, distance and size, reach, push and pull, the target bonuses, the type effect's strength, bleed, lifesteal, sweep, cooldown and mana changes, after-cast effects, duration and healing.
- **The strongest one counts:** the slow, stun and weaken from Crippling, Concussive and Weakening.
- **Costs:** mana × (1 + the mana changes), at least 0. Cooldown × (1 + the cooldown changes), at least 10% of it.

## Where mods act

```mermaid
flowchart TD
    B["The cast: BuildModifiers adds up the active mods"] --> COST["Its cost: Efficient (mana),<br/>Quickened and Concussive (cooldown)"]
    COST --> BUILD["The spell: damage × every multiplier<br/>(Volley, Pierce, Heavy Shot, Expanse, Concentrate,<br/>Brutal, Infused, Quickened), its shape<br/>(Volley, Pierce, Velocity, Heavy Shot, Expanse,<br/>Concentrate, Reach), how long it lasts (Prolonged),<br/>its heals and shields (Bolstering, Sanctuary)"]
    BUILD --> HIT["Each direct hit (SpellHit)"]
    HIT --> PRE["Before the damage: Finisher, Opener, Duelist,<br/>and Physical's bonus (twice with Infused)"]
    PRE --> DMG["The damage"]
    DMG --> POST["After it: the type effect (twice as strong with Infused,<br/>none with Brutal), then Bloodthirst, Sweep,<br/>and if the target lives: Shockwave or Implosion,<br/>Crippling, Concussive, Weakening, Rupture"]
    HIT --> PROJ["A projectile's first hit: Fork, Chain"]
    B --> AFTER["After the cast: Momentum, Evasive,<br/>then Echo 0.8 s later"]
```

- **Only direct hits get the riders.** Zone ticks, curses, bleeds, chain jumps, sweeps and splashes deal damage only, so no mod triggers another (see [damage.md](damage.md#from-a-hit-to-lost-health)).
- **Fork:** the two new projectiles hit like the first (same damage, mods and riders) but don't fork again. Each one's own first hit counts as a first hit too, so with Chain every fork also chains, and Fork on Hook pulls each enemy a fork hits.
- **Chain:** each jump deals 50% of the projectile's damage to the nearest enemy not yet struck within 5 m of the previous one, with no type effect or riders.
- **Echo:** 0.8 s after the cast, the spell runs again at the same point for 50% of its damage, unless the caster is stunned or dead by then. The echo doesn't echo again or repeat Momentum and Evasive.
- **Prolonged on damage over time** (Blight, Rend, Miasma): the damage per second stays the same and it lasts 40% longer, so it deals 40% more in total.

## Catalog

| Mod | Price | Works with | Effect |
|---|---|---|---|
| **Projectile** | | | |
| Volley | 550 | projectile spells | 2 more projectiles in a fan, ×0.8 damage |
| Fork | 650 | projectile spells | On its first hit a projectile splits into two, at ±30° |
| Pierce | 450 | projectile spells | Passes through every enemy in its path, ×0.85 damage |
| Chain | 550 | projectile spells | The first hit jumps to 2 more enemies within 5 m, for 50% each |
| Velocity | 350 | projectile spells | +40% projectile speed, flies 25% further |
| Heavy Shot | 450 | projectile spells | 50% bigger projectiles, ×1.3 damage, 30% slower |
| **Area** | | | |
| Expanse | 350 | area spells | ×1.3 area, ×0.9 damage |
| Concentrate | 350 | area spells that deal damage | ×0.75 area, ×1.3 damage |
| Echo | 550 | area spells cast on the ground that hit | The spell again at the same point 0.8 s later, for 50% |
| Shockwave | 450 | area spells that hit (not zones or auras) | Hits push enemies 1.5 m away from the centre |
| Implosion | 450 | area spells that hit (not zones or auras) | Hits pull enemies up to 1 m toward the centre |
| **Melee** | | | |
| Brutal | 450 | melee spells that deal damage | ×1.25 damage, no type effect |
| Reach | 450 | melee area spells | +1 m to cones, slams and melee circles |
| Rupture | 450 | melee spells that deal damage | Hits bleed (Physical) for 40% of the hit over 4 s, up to 3 bleeds per target |
| Sweep | 550 | single-target melee spells | Other enemies within 2 m of the target take 50% of the hit |
| Bloodthirst | 450 | melee spells that deal damage | Heals the caster for 12% of each hit |
| **Any damaging spell** | | | |
| Infused | 550 | spells that hit | ×1.15 damage, the type effect twice as strong |
| Finisher | 450 | spells that hit | +40% damage to targets below 35% health |
| Opener | 450 | spells that hit | +35% damage to targets above 90% health |
| Duelist | 450 | spells that hit | +25% damage to heroes, −25% to everything else |
| Crippling | 450 | spells that hit | Hits slow 25% for 1.5 s |
| Concussive | 550 | spells that hit | Hits stun 0.35 s, +30% cooldown |
| Weakening | 450 | spells that hit | Hit enemies take 10% more damage for 3 s |
| **Any spell** | | | |
| Quickened | 350 | any spell | −20% cooldown, ×0.85 damage |
| Efficient | 350 | any spell | −35% mana cost |
| Momentum | 350 | any spell | After the cast, +25% move speed fading over 2 s |
| **Duration, movement, ally** | | | |
| Prolonged | 550 | spells with a duration | Zones, damage over time, buffs, shields, stealth and taunts last 40% longer |
| Evasive | 450 | movement spells | After the cast, the caster takes 25% less damage for 2 s |
| Bolstering | 450 | heals and shields | Heals and shields 30% stronger |
| Sanctuary | 450 | heals and shields | Allies healed or shielded take 15% less damage for 3 s |

The target bonuses (Finisher, Opener, Duelist) add up with each other before multiplying the hit. While `GameBuilder.TestPrices` is on, every item in the shop costs 1.

## Which mods fit which shop spells

Worked out from the mods' rules and the spells' tags, damage and targeting, as `ModDefinition.Supports` checks them.

| Mod | Spells | Which |
|---|---|---|
| Volley, Fork, Pierce, Chain, Velocity, Heavy Shot | 6 | Bolt, Lance, Blight, Snare, Hook, Mending Wave |
| Expanse | 8 | Eruption, Miasma, Vortex, Rend, Sunder, Challenge, Riposte, Rally |
| Concentrate | 6 | Eruption, Miasma, Vortex, Rend, Sunder, Riposte |
| Echo | 4 | Eruption, Vortex, Rend, Sunder |
| Shockwave, Implosion | 5 | Eruption, Vortex, Rend, Sunder, Riposte |
| Brutal, Rupture, Bloodthirst | 6 | Rend, Sunder, Charge, Shadowstep, Riposte, Drain Strike |
| Reach | 4 | Rend, Sunder, Challenge, Riposte |
| Sweep | 3 | Charge, Shadowstep, Drain Strike |
| Infused, Finisher, Opener, Duelist, Crippling, Concussive, Weakening | 14 | every spell but Miasma, Challenge, Ward, Rally, Empower and Vanish |
| Quickened, Efficient, Momentum | 20 | all |
| Prolonged | 8 | Blight, Miasma, Rend, Challenge, Ward, Rally, Empower, Vanish |
| Evasive | 3 | Charge, Shadowstep, Vanish |
| Bolstering, Sanctuary | 3 | Mending Wave, Ward, Rally |

- **Most mods:** Rend (20 of 30), Sunder (19), Riposte and Mending Wave (18).
- **Fewest:** Empower (4: Quickened, Efficient, Momentum, Prolonged) and Vanish (5).
- **Fits but does nothing:** Bolstering and Sanctuary fit Rally through its Ally tag, but Rally neither heals nor shields, so they have no effect on it.
