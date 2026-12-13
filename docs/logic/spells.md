# Shop spells

The 20 spells bought in the shop and cast from W and E (Q holds the hero's signature spell, see the [hero pages](README.md#heroes)). This page covers what every shop spell has, what each spell type does from cast to hit, and the numbers of each spell. Signature spells and ultimates are on the hero pages, and mods on [mods.md](mods.md).

**Source files:** `Assets/_Project/Editor/GameBuilder.ShopSpells.cs` (the 20 spells and their numbers); in `Assets/_Project/Scripts/`: `Abilities/AbilityDefinition.cs`, `Abilities/AbilityCaster.cs` (ranks, sockets, casting), the spell types `Abilities/ProjectileSpell.cs`, `BurstSpell.cs`, `MeleeSpell.cs`, `ZoneSpell.cs`, `ChargeSpell.cs`, `TauntSpell.cs`, `BlinkStrikeSpell.cs`, `ParrySpell.cs`, `StrikeSpell.cs`, `ShieldSpell.cs`, `RallySpell.cs`, `EmpowerSpell.cs`, `StealthSpell.cs`, and what they use: `Abilities/SpellProjectile.cs`, `SpellArea.cs`, `SpellHit.cs`, `GroundZone.cs`, `Statuses/Affliction.cs`, `AttackBonus.cs`, `Parry.cs`, `Shield.cs`, `Stealth.cs`, `Taunt.cs`, `Root.cs`

## What every shop spell has

- **Adaptive:** it deals the caster's base damage type and takes a name per type ("Bolt" is a Firebolt for a Fire hero, an Arrow for a Physical one; see [Names per damage type](#names-per-damage-type)) and the hero's colours.
- **Type effect:** most spells' direct hits also get the damage type's effect (Fire burns, Frost slows...; see [damage.md](damage.md#type-effects-spells-with-typeeffects-on)). Miasma, Challenge, Ward, Rally, Empower and Vanish don't.
- **Ranks 1 to 5,** learned with skill points at hero levels 1, 3, 5, 7 and 9. Damage, cooldown and mana change per rank; the tables below give rank 1 → rank 5.
- **Targeting:** at a point on the ground, on a unit (an enemy or an ally), or instant (on key press).
- **Tags:** Projectile, Area, Melee, Duration, Movement, Ally. They decide which mods work with the spell ([mods.md](mods.md)), and a root blocks spells with Movement.
- **Three mod sockets** in its slot ([mods.md](mods.md#sockets)).
- **Price:** the cost in the tables. While `GameBuilder.TestPrices` is on, every item in the shop costs 1.

## From cast to hit

Every spell is cast the same way ([spell-cast.md](spell-cast.md)); only the last step, `Execute`, is the spell type's own.

```mermaid
flowchart TD
    C["TryCast: the checks, pay the mana,<br/>start the cooldown (see spell-cast.md)"] --> M["BuildModifiers: the spell's damage type<br/>(the hero's base type), the hero's spell damage,<br/>then each active mod"]
    M --> ST["The caster's stealth ends<br/>and it is seen"]
    ST --> EX["Execute: the spell type's own steps<br/>(the diagrams below)"]
    EX --> D{"How does its damage land?"}
    D -->|"a direct hit: projectile, area,<br/>strike, Charge, attack bonus"| H["SpellHit.Deal: target bonuses, damage,<br/>then the type effect and the mods' riders<br/>(see damage.md)"]
    D -->|"over time or passed on: zone ticks,<br/>curses, bleeds, burns, chain jumps,<br/>splash, Ward's burst"| T["Damage only:<br/>no type effect, no mod riders"]
    EX --> AC["After the cast: Momentum, Evasive, Echo<br/>(see mods.md)"]
```

Stuns from spells (Eruption's bullseye, Sunder, Charge, Riposte) and Challenge's taunt get the hero's ascension stun bonus on top.

## Spell types

### Projectile: Bolt, Lance, Blight, Snare, Hook, Mending Wave

```mermaid
flowchart TD
    C["Cast toward a point"] --> W{"A wind-up?<br/>(Lance: 0.35 s)"}
    W -->|no| F
    W -->|yes| WL["The path flashes, the caster channels"] --> WS{"Stunned or dead<br/>at the end of it?"}
    WS -->|yes| X["Nothing fires"]
    WS -->|no| F["Fire 1 projectile<br/>(Volley: 2 more, fanned 12° apart)"]
    F --> FLY["It flies at its speed up to its distance"]
    FLY -.-> AL["Mending Wave: heals each allied hero<br/>it passes once (not the caster)"]
    FLY --> HIT{"Touches an enemy?"}
    HIT -->|"no, and its distance is used up"| END["Gone"]
    HIT -->|yes| DEAL["SpellHit.Deal on it<br/>(Lance: up to +40% damage,<br/>growing with the distance flown)"]
    DEAL --> RID["Then a root (Snare), a curse (Blight),<br/>a burn (mods)"]
    RID --> FIRST{"Its first hit?"}
    FIRST -->|yes| FX["Fork: 2 new projectiles at ±30°<br/>Chain: jumps on for 50% (see mods.md)<br/>Hook: pulls the enemy to the caster"]
    FIRST -->|no| PI
    FX --> PI{"Pierces?<br/>(Lance, Mending Wave, Pierce mod)"}
    PI -->|yes| FLY
    PI -->|no| END
```

- **Blight's curse** deals its damage over 5 s, in ticks every 0.5 s. A new curse on the same target replaces the old one, keeping the stronger damage and the longer time. If the target dies cursed, the curse jumps with its remaining time to the caster's nearest enemy within 5 m.
- **Snare's root** stops the target moving, dashing and leaping, but it can still attack and cast.
- **Hook** pulls the target to just in front of the caster, in 0.1 to 0.5 s depending on the distance.

### Burst: Eruption, Vortex

```mermaid
flowchart TD
    C["Cast at a point in range<br/>(Eruption 10 m, Vortex 9 m)"] --> R["A warning circle<br/>(Eruption 3 m, Vortex 3.5 m)"]
    R --> WAIT["Wait: Eruption 0.8 s, Vortex 0.6 s<br/>(it lands even if the caster is stunned or dies)"]
    WAIT --> PULL{"Vortex?"}
    PULL -->|yes| PI["Every enemy inside is<br/>pulled to the centre"] --> HIT
    PULL -->|no| HIT["Every enemy inside: SpellHit.Deal"]
    HIT --> IN{"Within 1.2 m of the centre?<br/>(Eruption's bullseye)"}
    IN -->|yes| STUN["Stunned 1 s"]
    IN -->|no| SL["Slowed: Eruption 30% for 1.5 s,<br/>Vortex 40% for 1 s"]
```

### Melee: Rend, Sunder

```mermaid
flowchart TD
    C["Cast toward a point"] --> K{"Shape"}
    K -->|"Rend: a cone"| CO["60° cone, 3 m long"]
    K -->|"Sunder: a line"| WU["0.4 s wind-up, the caster channels"] --> SC{"Stunned or dead<br/>at the end of it?"}
    SC -->|yes| X["No slam"]
    SC -->|no| LI["A line 5 m long and 1.5 m wide<br/>from the caster's edge"]
    CO --> H["Every enemy inside: SpellHit.Deal"]
    LI --> H
    H --> E1["Rend: a bleed. Up to 3 bleeds from Rend run<br/>on the same target, a 4th replaces the oldest"]
    H --> E2["Sunder: stunned 0.75 s, and takes<br/>15% more damage for 4 s"]
```

Area mods scale the cone and the line, and Reach adds 1 m to them.

### Zone: Miasma

```mermaid
flowchart TD
    C["Cast at a point within 9 m"] --> Z["A 3 m zone on the ground for 4 s"]
    Z --> T["Every 0.25 s, each enemy inside:"]
    T --> T1["is slowed 20% for 0.4 s,<br/>so the slow ends soon after it leaves"]
    T --> T2["takes a quarter of the damage per second"]
    T2 --> N["Ticks aren't direct hits:<br/>no type effect, no hit mods"]
```

### Charge

```mermaid
flowchart TD
    C["Cast toward a point"] --> P["Rush 8 m at 20 m/s (stopping at walls),<br/>taking 30% less damage meanwhile"]
    P --> T{"An enemy within 0.6 m?<br/>(structures are ignored)"}
    T -->|"a creep or another non-hero"| CR["It takes the damage (no stun)<br/>and is pushed 1.5 m aside"] --> P
    T -->|"an enemy hero"| STOP["Stop at it"] --> H["It takes the damage<br/>and is stunned 1 s"]
    T -->|"none by the end"| END["The rush ends, no hero hit"]
```

### Attack bonuses: Shadowstep, Empower

```mermaid
flowchart TD
    S["Shadowstep on an enemy within 7 m"] --> TP["Teleport behind it, face it,<br/>start attacking it"]
    TP --> A1["The next attack within 3 s: + the bonus<br/>+ 10% of the target's missing health"]
    E["Empower"] --> A2["For 5 s: +20% attack speed,<br/>and every attack: + the bonus"]
    A2 --> SP["Every 3rd attack: enemies within 2 m<br/>of the target also take the bonus"]
    A1 --> L["The bonus is a separate hit of the hero's type,<br/>landing with the attack (a ranged attack's<br/>when its shot would)"]
    A2 --> L
```

Shadowstep's bonus is a direct hit with the spell's mods and type effect. Empower's bonus has neither, and its splash is damage only.

### Riposte

```mermaid
flowchart TD
    C["Cast: a 1 s stance"] --> S["Takes no damage, moves 50% slower,<br/>counts the damage blocked from enemy heroes"]
    S --> E{"At the end: did an<br/>enemy hero hit it?"}
    E -->|no| R["Half of Riposte's remaining<br/>cooldown comes back"]
    E -->|yes| H["Strike everything within 3 m:<br/>the damage + 25% of what it blocked,<br/>and stun 1 s"]
```

### Vanish

```mermaid
flowchart TD
    C["Vanish"] --> S["Invisible to enemies for 3 to 4 s,<br/>25% faster"]
    S --> SEE["Enemies can't see, click or single-target it,<br/>and creeps, towers and bots ignore it.<br/>Areas and skillshots still hit it."]
    S --> REV["An enemy tower within 7 m reveals it.<br/>Enemies within 4 m see a faint shimmer."]
    S --> END{"It ends when"}
    END -->|"the time runs out"| N["No ambush"]
    END -->|"it attacks or casts"| AMB["Ambush ready for 1.5 s"]
    AMB --> HIT["Its next damage to an enemy:<br/>+30%, and the enemy is slowed 40% for 1.5 s"]
```

### Ward

```mermaid
flowchart TD
    C["Ward an allied hero within 8 m,<br/>or yourself"] --> S["A shield that takes damage before health, for 3 s.<br/>A new shield replaces the old one."]
    S --> E["It breaks or runs out"]
    E --> B{"Is the hero alive?"}
    B -->|yes| BU["Burst: enemies within 2.5 m take<br/>half the shield's starting size"]
    B -->|no| N["No burst"]
```

### Single steps: Drain Strike, Challenge, Rally

| Spell | Type | What it does |
|---|---|---|
| Drain Strike | `StrikeSpell` | Strikes an enemy within 2.5 m (a direct hit), then heals the caster for 50% of the damage dealt to a hero, or 25% to anything else. |
| Challenge | `TauntSpell` | Every enemy within 4 m is taunted: it can only attack the caster (no walking away, no spells), structures excepted. The caster takes 30% less damage for 4 s. |
| Rally | `RallySpell` | The caster and every allied hero within 7 m: +30% move speed fading out over 2.5 s, and more attack speed for 4 s. |

## Catalog

Numbers per rank are rank 1 → rank 5 (in even steps). Cooldowns in seconds.

### Ranged

| Spell | Type and targeting | Tags | Price | Cooldown | Mana | What it does |
|---|---|---|---|---|---|---|
| Bolt | Projectile, point | Projectile | 400 | 3 → 2 | 25 → 33 | 70 → 190 damage to the first enemy hit. Fast (24 m/s), 13 m, narrow. |
| Lance | Projectile, point | Projectile | 550 | 10 → 8 | 60 → 80 | 0.35 s wind-up, then 90 → 250 damage to every enemy in a line. Very fast (40 m/s), 18 m, up to +40% damage at full distance. |
| Eruption | Burst, point (10 m) | Area | 500 | 9 → 7 | 60 → 80 | After 0.8 s, 90 → 230 damage in 3 m. Within 1.2 m of the centre: stunned 1 s, otherwise slowed 30% for 1.5 s. |
| Blight | Projectile, point | Projectile, Duration | 450 | 7 → 5 | 45 → 65 | 20 damage to the first enemy hit, then a curse of 120 → 300 over 5 s that jumps on if it dies. 20 m/s, 12 m. |
| Miasma | Zone, point (9 m) | Area, Duration | 500 | 12 → 10 | 70 → 90 | A 3 m zone for 4 s: enemies inside are slowed 20% and take 30 → 70 damage per second. No type effect. |
| Snare | Projectile, point | Projectile | 550 | 13 → 10 | 70 | 50 → 150 damage to the first enemy hit, and a root of 1.2 → 1.6 s. Slower (16 m/s), 12 m. |
| Vortex | Burst, point (9 m) | Area | 600 | 16 → 12 | 90 | After 0.6 s, every enemy in 3.5 m is pulled to the centre, takes 60 → 180 damage and is slowed 40% for 1 s. |
| Hook | Projectile, point | Projectile | 600 | 16 → 12 | 80 | 60 → 160 damage to the first enemy hit, and pulls it to the caster. 22 m/s, 12 m, narrow. |

### Melee

| Spell | Type and targeting | Tags | Price | Cooldown | Mana | What it does |
|---|---|---|---|---|---|---|
| Rend | Melee cone, point | Melee, Area, Duration | 400 | 3 → 2 | 20 → 30 | 40 → 100 damage in a 60° cone, 3 m, and a bleed of 60 → 140 over 4 s, up to 3 bleeds per target. |
| Sunder | Melee line, point | Melee, Area | 550 | 11 → 8 | 60 → 80 | 0.4 s wind-up, then 100 → 260 damage along a 5 m line, a 0.75 s stun, and the enemies take 15% more damage for 4 s. |
| Charge | Charge, point | Melee, Movement | 550 | 16 → 12 | 70 | Rush 8 m: 70 → 170 damage and a 1 s stun to the first enemy hero reached. Creeps on the way take the damage and are pushed aside. 30% less damage taken while charging. |
| Challenge | Taunt, instant | Melee, Area, Duration | 600 | 18 → 14 | 80 | Enemies within 4 m are taunted for 1.25 / 1.4 / 1.5 / 1.6 / 1.75 s. The caster takes 30% less damage for 4 s. No damage. |
| Shadowstep | Blink strike, enemy (7 m) | Melee, Movement | 550 | 14 → 10 | 60 | Teleport behind an enemy. The next attack within 3 s deals 60 → 180 more, plus 10% of the target's missing health. |
| Riposte | Parry, instant | Melee, Area | 500 | 14 → 10 | 50 | 1 s stance that blocks all damage, 50% slower. If an enemy hero hit it: 80 → 240 damage + 25% of what it blocked within 3 m, and a 1 s stun. If not: half the remaining cooldown back. |
| Drain Strike | Strike, enemy (2.5 m) | Melee | 450 | 8 → 6 | 40 → 60 | 80 → 240 damage, and heals the caster for 50% of it against heroes, 25% against anything else. |

### Any range

| Spell | Type and targeting | Tags | Price | Cooldown | Mana | What it does |
|---|---|---|---|---|---|---|
| Mending Wave | Projectile, point | Projectile, Ally | 500 | 10 → 8 | 70 → 90 | A wide (2 m) wave that passes through everything, 16 m/s, 12 m: 50 → 150 damage to enemies, heals allied heroes it passes for 60 → 160. |
| Ward | Shield, ally (8 m) | Ally, Duration | 500 | 12 → 9 | 60 → 80 | A shield of 80 → 240 for 3 s. When it breaks or runs out, enemies within 2.5 m take half its size. No type effect. |
| Rally | Rally, instant | Ally, Duration, Area | 450 | 20 → 16 | 80 | The caster and allied heroes within 7 m: +30% move speed fading over 2.5 s, +20% → +40% attack speed for 4 s. |
| Empower | Empower, instant | Duration | 500 | 14 → 10 | 50 | For 5 s: +20% attack speed, attacks deal 20 → 60 more damage of the hero's type, and every 3rd one splashes within 2 m. |
| Vanish | Stealth, instant | Movement, Duration | 600 | 24 → 18 | 70 | Invisible to enemies for 3 → 4 s, 25% faster. The first hit after it ends by attacking or casting deals 30% more and slows 40% for 1.5 s. |

## Names per damage type

Each spell takes the name of the caster's base damage type.

| Spell | Fire | Frost | Nature | Lightning | Physical | Air |
|---|---|---|---|---|---|---|
| Bolt | Firebolt | Frostbolt | Thorn Dart | Spark | Arrow | Wind Dart |
| Lance | Solar Lance | Glacial Spear | Briar Spear | Lightning Lance | Ballista Bolt | Piercing Gale |
| Eruption | Eruption | Ice Burst | Root Burst | Thunderclap | Boulder Drop | Downdraft |
| Blight | Immolate | Frostbite | Venom | Overload | Barbed Shot | Suffocate |
| Miasma | Scorched Earth | Hoarfrost | Miasma | Static Field | Caltrops | Dust Storm |
| Snare | Cinder Chain | Frost Shackle | Entangle | Static Bind | Bola | Air Shackle |
| Vortex | Firewhirl | Maelstrom | Grasping Vines | Magnetize | Gravity Well | Vortex |
| Hook | Ember Chain | Ice Hook | Vine Lash | Arc Tether | Grappling Hook | Downwind |
| Rend | Searing Cut | Rime Cut | Thorn Rake | Shock Slash | Rend | Razor Wind |
| Sunder | Magma Slam | Glacier Slam | Earthsplitter | Thunder Slam | Sunder | Sky Hammer |
| Charge | Blazing Charge | Frost Rush | Stampede | Thunder Rush | Charge | Gale Rush |
| Challenge | Ember Roar | Frost Roar | Wild Roar | Thunder Roar | Challenge | Howling Gale |
| Shadowstep | Flame Step | Frost Step | Thicket Step | Blink Strike | Shadowstep | Wind Step |
| Riposte | Ember Parry | Ice Parry | Bark Parry | Static Parry | Riposte | Wind Parry |
| Drain Strike | Cinder Drain | Frost Siphon | Life Drain | Siphon Strike | Bloodletting | Breath Thief |
| Mending Wave | Phoenix Wave | Tidal Mend | Verdant Wave | Galvanic Wave | Mending Wave | Zephyr |
| Ward | Flame Ward | Ice Barrier | Barkskin | Static Shield | Iron Ward | Wind Ward |
| Rally | Battle Fervor | Cold Resolve | Wild Call | Overcharge | Rally | Fair Winds |
| Empower | Flaming Edge | Frost Edge | Venom Edge | Charged Edge | Keen Edge | Wind Edge |
| Vanish | Smokescreen | Frost Mist | Camouflage | Flicker | Vanish | Fade |
