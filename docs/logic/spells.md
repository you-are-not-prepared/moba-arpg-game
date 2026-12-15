# Shop spells

The 40 spells bought in the shop and cast from W and E (Q holds the hero's signature spell, see the [hero pages](README.md#heroes)). This page covers what every shop spell has, what each spell type does from cast to hit, and the numbers of each spell. Signature spells and ultimates are on the hero pages, and mods on [mods.md](mods.md).

**Source files:** `Assets/_Project/Editor/GameBuilder.ShopSpells.cs` (the first 20 spells and their numbers) and `GameBuilder.ShopSpells2.cs` (the spells added in content round 2); in `Assets/_Project/Scripts/`: `Abilities/AbilityDefinition.cs`, `Abilities/AbilityCaster.cs` (ranks, sockets, casting), the spell types `Abilities/ProjectileSpell.cs`, `BurstSpell.cs`, `MeleeSpell.cs`, `ZoneSpell.cs`, `ChargeSpell.cs`, `ChargedSpell.cs`, `SurgeSpell.cs`, `BarrageSpell.cs`, `LeashSpell.cs`, `LatchSpell.cs`, `DreadSpell.cs`, `AuraSpell.cs`, `BuffSpell.cs`, `BlinkSpell.cs`, `PurifySpell.cs`, `LifelineSpell.cs`, `SoulLinkSpell.cs`, `SentrySpell.cs`, `TauntSpell.cs`, `BlinkStrikeSpell.cs`, `ParrySpell.cs`, `StrikeSpell.cs`, `ShieldSpell.cs`, `RallySpell.cs`, `EmpowerSpell.cs`, `StealthSpell.cs`, and what they use: `Abilities/SpellProjectile.cs`, `SpellArea.cs`, `SpellHit.cs`, `GroundZone.cs`, `Statuses/Affliction.cs`, `AttackBonus.cs`, `Parry.cs`, `Shield.cs`, `Stealth.cs`, `Taunt.cs`, `Root.cs`, `Silence.cs`, `Tether.cs`, `TimedStatus.cs`, `Wither.cs`, `Hex.cs`, `Fear.cs`, `Blind.cs`, `HealOverTime.cs`, `SoulLink.cs`, `Heroes/AttackRiders.cs` (thorns), `Heroes/SentryWard.cs`

## What every shop spell has

- **Adaptive:** it deals the caster's base damage type and takes a name per type ("Bolt" is a Firebolt for a Fire hero, an Arrow for a Physical one; see [Names per damage type](#names-per-damage-type)) and the hero's colours.
- **Type effect:** most spells' direct hits also get the damage type's effect (Fire burns, Frost slows...; see [damage.md](damage.md#type-effects-spells-with-typeeffects-on)). Miasma, Challenge, Ward, Rally, Empower, Vanish, Hex, Whirl and Spiked Guard don't, nor do the spells without damage (Blink, Purify, Lifeline, Soul Link, Sentry).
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

Stuns from spells (Eruption's bullseye, Sunder, Charge, Riposte, Leash, Latch), Challenge's taunt and Dread's fear get the hero's ascension stun bonus on top.

## Spell types

### Projectile: Bolt, Lance, Blight, Snare, Hook, Mending Wave, Seeker, Glaive, Hex, Leash, Latch

```mermaid
flowchart TD
    C["Cast toward a point<br/>(Seeker: on an enemy within 11 m)"] --> W{"A wind-up?<br/>(Lance: 0.35 s)"}
    W -->|no| F
    W -->|yes| WL["The path flashes, the caster channels"] --> WS{"Stunned or dead<br/>at the end of it?"}
    WS -->|yes| X["Nothing fires"]
    WS -->|no| F["Fire 1 projectile<br/>(Volley: 2 more, fanned 12° apart)"]
    F --> FLY["It flies at its speed up to its distance<br/>(Seeker: steers after its target until it hits;<br/>Glaive: then flies back to the caster)"]
    FLY -.-> LOST["Seeker: gone if the target dies, hides,<br/>gets 16 m away from it, or after 4x its distance"]
    FLY -.-> AL["Mending Wave: heals each allied hero<br/>it passes once (not the caster)"]
    FLY --> HIT{"Touches an enemy?<br/>(Seeker: only its target;<br/>Hex, Leash: only heroes, it flies through the rest)"}
    HIT -->|"no, and its distance is used up"| END["Gone"]
    HIT -->|yes| DEAL["SpellHit.Deal on it, if it has damage<br/>(Lance: up to +40% damage,<br/>growing with the distance flown)"]
    DEAL --> RID["Then a root (Snare), a curse (Blight),<br/>a hex (Hex), a burn (mods)"]
    RID --> FIRST{"Its first hit?"}
    FIRST -->|yes| FX["Fork: 2 new projectiles at ±30°<br/>Chain: jumps on for 50% (see mods.md)<br/>Hook: pulls the enemy to the caster<br/>Latch: pulls the caster to the enemy<br/>Leash: tethers the hero (below)"]
    FIRST -->|no| PI
    FX --> PI{"Pierces?<br/>(Lance, Mending Wave, Glaive, Pierce mod)"}
    PI -->|yes| FLY
    PI -->|no| END
```

- **Blight's curse** deals its damage over 5 s, in ticks every 0.5 s. A new curse on the same target replaces the old one, keeping the stronger damage and the longer time. If the target dies cursed, the curse jumps with its remaining time to the caster's nearest enemy within 5 m.
- **Snare's root** stops the target moving, dashing and leaping, but it can still attack and cast.
- **Hook** pulls the target to just in front of the caster, in 0.1 to 0.5 s depending on the distance.
- **Glaive** turns back when its 10 m are used up and flies to the caster, hitting every enemy again on the way back (each enemy once per direction; forks, chains and other first-hit effects only once). It is gone when it reaches the caster, or if the caster dies.
- **Seeker** is done once it hits its target, even with Pierce; Fork's two new projectiles fly straight, they don't home.
- **Hex** (a status, crowd control): for 1 to 1.5 s the hero can't attack or cast (`CastBlock.Hexed`, checked right after Stunned), moves 30% slower and shrinks to a small critter. The cleanse and Unstoppable remove it.
- **Latch** pulls the caster to just in front of the enemy hit (hero or creep) at 22 m/s, unless the caster is stunned or rooted by then; a hero is stunned 0.5 s when the caster arrives.
- **Leash** tethers the hero hit to the caster for 2 s:

```mermaid
flowchart TD
    H["Leash hits an enemy hero:<br/>its damage, then a tether for 2 s"] --> D{"Every moment: more than 7 m<br/>from the caster, cleansed, Unstoppable,<br/>or the caster dead?"}
    D -->|yes| SN["The tether snaps: nothing more"]
    D -->|"no, for the whole 2 s"| HELD["50% of the damage again<br/>and a 1 s stun"]
```

### Barrage (an aimed channel)

```mermaid
flowchart TD
    C["Cast toward a point"] --> CH["The caster channels 1.2 s: it can't move,<br/>attack or cast (Busy), but it turns<br/>(Nimble: walks at 60%; Quickdraw: 0.84 s)"]
    CH --> AIM["Meanwhile the aim follows the cursor<br/>(sent to the game server 10 times a second;<br/>bots aim at the hero they fight)"]
    CH --> B["Every 0.2 s, 6 times: unless stunned, hexed<br/>(not with Focused) or dead, a bolt toward<br/>the aim, hitting the first enemy"]
```

### Charged: Surge (and Sable's Long Draw)

Hold the key to charge, let go to cast; the shared base is `ChargedSpell`.

```mermaid
flowchart TD
    K["Key down: the charge starts<br/>(the mana and cooldown are paid now),<br/>a bar over the hero fills"] --> SL["The caster moves 30% slower while charging<br/>(Nimble: half that)"]
    K --> UP{"What comes first?"}
    UP -->|"key up (a recast at the cursor)"| R["Released: charge = held time / 1.2 s (up to 1;<br/>Quickdraw: / 0.84 s)"]
    UP -->|"stunned (not with Focused), or 4 s held"| X["The charge is lost"]
    R --> W["A wave in a 40° cone toward the cursor:<br/>5 to 9 m long and 60% to 100% damage<br/>with the charge, to every enemy in it"]
    W --> F{"Fully charged?"}
    F -->|yes| P["Each one hit is pushed 1.5 m away"]


### Burst: Eruption, Vortex, Wither, Null Field, Blinding Flash

```mermaid
flowchart TD
    C["Cast at a point in range<br/>(Eruption 10 m, Vortex 9 m,<br/>Wither 9 m, Null Field 8 m,<br/>Blinding Flash 7 m)"] --> R["A warning circle<br/>(Eruption 3 m, Vortex 3.5 m,<br/>Wither 3 m, Null Field 2.5 m,<br/>Blinding Flash 3 m)"]
    R --> WAIT["Wait: Eruption 0.8 s, Vortex 0.6 s,<br/>Wither 0.5 s, Null Field 0.6 s,<br/>Blinding Flash 0.25 s<br/>(it lands even if the caster is stunned or dies)"]
    WAIT --> PULL{"Vortex?"}
    PULL -->|yes| PI["Every enemy inside is<br/>pulled to the centre"] --> HIT
    PULL -->|no| HIT["Every enemy inside: SpellHit.Deal"]
    HIT --> IN{"Within 1.2 m of the centre?<br/>(Eruption's bullseye)"}
    IN -->|yes| STUN["Stunned 1 s"]
    IN -->|no| SL["Slowed: Eruption 30% for 1.5 s,<br/>Vortex 40% for 1 s"]
    HIT --> WI["Wither: withered 5 s<br/>Null Field: silenced 1 to 1.5 s<br/>Blinding Flash: blinded 2 to 3 s"]
```

- **Withered** (a status, not crowd control): heals and shields on the unit are worth half (`Unit.Heal`, `Shield.Apply`); the Withering mod's lighter wither leaves 70%, and the stronger one running counts. A neutral's reset to full health when it walks home isn't affected. The cleanse removes it.
- **Silenced** (crowd control): no spells, but attacks and moving still work.
- **Blinded** (crowd control): the unit's attacks miss: it still swings or shoots and its attack timer runs, but they deal no damage and land nothing (no on-hit effects, no thorns); "miss" shows instead of a number. Spells still hit. Creeps, towers and monsters can be blinded too.

### Melee: Rend, Sunder, Reap, Leap Slam

```mermaid
flowchart TD
    C["Cast toward a point"] --> K{"Shape"}
    K -->|"Rend, Reap: a cone"| CO["Rend: 60° cone, 3 m long<br/>Reap: 90°, 3 m"]
    K -->|"Leap Slam: a leap"| LP["Leap to the point (up to 6 m)<br/>in 0.4 s, over anything"] --> LA["Lands: a 2.5 m circle"] --> H
    K -->|"Sunder: a line"| WU["0.4 s wind-up, the caster channels"] --> SC{"Stunned or dead<br/>at the end of it?"}
    SC -->|yes| X["No slam"]
    SC -->|no| LI["A line 5 m long and 1.5 m wide<br/>from the caster's edge"]
    CO --> H["Every enemy inside: SpellHit.Deal"]
    LI --> H
    H --> E1["Rend: a bleed. Up to 3 bleeds from Rend run<br/>on the same target, a 4th replaces the oldest"]
    H --> E2["Sunder: stunned 0.75 s, and takes<br/>15% more damage for 4 s"]
    H --> E3["Leap Slam: slowed 30% for 1.5 s"]
    H --> RK{"Reap: did the hit kill?"}
    RK -->|"an enemy hero"| RS["Reap's cooldown resets"]
    RK -->|"only creeps or monsters"| RF["30% of its cooldown back"]
```

Only what the hit itself kills counts for Reap (not a burn or bleed that finishes the target later).

Area mods scale the cone and the line, and Reach adds 1 m to them.

### Whirl

Built like the Whirlwind ultimate (`AuraSpell`): for 1.5 s the caster keeps moving and every 0.5 s (3 times) every enemy within 2.5 m takes the damage. Aura ticks aren't direct hits: no type effect.

### Spiked Guard

A `BuffSpell`: for 4 s the caster takes 15% less damage, and every enemy attack that lands on it (attacks only, not spells) deals the thorns damage of the caster's type back to the attacker (`AttackRiders` thorns, as Fen's Thornhide, but without Thornhide's healing). Structures aren't hit back.

### Dread

```mermaid
flowchart TD
    C["Instant: a roar"] --> E["Every enemy within 3.5 m<br/>(structures aside)"]
    E --> D["SpellHit.Deal"] --> F["Feared 1 to 1.5 s (crowd control):<br/>runs straight away from where the caster stood"]
    F --> F1["No attacks (Attacker), no spells (CastBlock.Feared)"]
    F --> F2["Orders are ignored: HeroController, BotBrain,<br/>CreepAI and NeutralAI walk it away each frame"]
```

The cleanse and Unstoppable remove a fear, and Unstoppable units can't be feared.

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

### Blink

`BlinkSpell`: the caster is placed at once up to 6 m toward the click (a click further away still blinks the full 6 m). Over walls too: the furthest walkable spot on that line, checked every 0.5 m back from the end. A root blocks it (Movement).

### Purify

```mermaid
flowchart TD
    K["Key pressed, even while stunned, hexed,<br/>feared, taunted, silenced or rooted<br/>(CastWhileDisabled; a channel, the cooldown<br/>or no mana still block it)"] --> C["Cleanse the caster: stun, root, slow, taunt,<br/>silence, hex, fear, blind, Chill, tethers,<br/>burns, afflictions, weaken, wither, shred"]
    C --> U["Unstoppable 1 s"] --> F["20% faster for 1.5 s"]
```

### Lifeline

An allied hero within 8 m, or the caster: a heal over time (`HealOverTime`) of 4 heals, one a second, each a quarter of the total (with the caster's heal bonuses), and doubled if the hero is below 40% health at that moment. A new Lifeline replaces the old one. Wither halves each heal. A green ring shows while it lasts.

### Soul Link

```mermaid
flowchart TD
    C["An allied hero within 8 m (not the caster)"] --> L["Linked for 4 s, a line between them"]
    L --> D["Each enemy hit on the ally: 30% of it<br/>goes to the caster instead (after a Bulwark share)"]
    L --> B{"Every moment: more than 10 m apart,<br/>or either of them dead?"}
    B -->|yes| X["Broken: nothing more"]
    B -->|"no, for the whole 4 s"| H["Both heal 40 → 120"]
```

A new link on the same ally replaces the old one. Linking isn't crowd control: Unstoppable and the cleanse don't stop it.

### Sentry

```mermaid
flowchart TD
    C["Cast at a point within 6 m"] --> R{"The caster already has 2 wards?"}
    R -->|yes| O["The oldest one goes"] --> W
    R -->|no| W["A ward (SentryWard) for 60 → 100 s"]
    W --> S["Its team sees within 7 m (a sight radius,<br/>walls still block it)"]
    W --> V["Enemy stealth and traps within 4 m<br/>are revealed to its team"]
    W --> K["Enemies see it in their sight; any 2 attacks kill it<br/>(spells do nothing); 10 gold to the killer"]
    W --> N["Creeps, towers, turrets and attack-move<br/>never pick it on their own"]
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
| Seeker | Projectile, enemy (11 m) | Projectile | 450 | 6 → 4 | 35 → 45 | 60 → 160 damage. A slow orb (14 m/s) that follows its target until it hits; lost if the target gets 16 m away or out of sight. |
| Glaive | Projectile, point | Projectile | 450 | 7 → 5 | 40 → 50 | 55 → 155 damage to every enemy it passes, out 10 m and back to the caster (each enemy can be hit both ways). 18 m/s. |
| Barrage | Aimed channel, point | Projectile, Duration | 500 | 10 → 8 | 60 → 80 | 6 bolts over 1.2 s toward the cursor, 25 → 53 damage each to the first enemy hit. 26 m/s, 11 m. The caster turns but can't move. |
| Surge | Charged cone, point | Area | 500 | 9 → 7 | 50 → 70 | Hold up to 1.2 s (30% slower), release: a 40° cone 5 → 9 m long by the charge, 60% → 100% of 110 → 270 damage. Fully charged, it pushes 1.5 m. |
| Wither | Burst, point (9 m) | Area, Duration | 500 | 12 → 9 | 60 → 70 | After 0.5 s, 60 → 160 damage in 3 m, and the enemies are withered for 5 s: heals and shields on them are worth half. |
| Null Field | Burst, point (8 m) | Area | 600 | 16 → 12 | 80 | After 0.6 s, 40 → 120 damage in 2.5 m and a silence of 1 / 1.1 / 1.2 / 1.3 / 1.5 s. |
| Hex | Projectile, point | Projectile | 650 | 20 → 16 | 90 | Flies through everything but heroes; the first enemy hero hit is hexed for 1 / 1.1 / 1.2 / 1.3 / 1.5 s: no attacks or spells, 30% slower. No damage, no type effect. 18 m/s, 9 m. |
| Leash | Projectile, point | Projectile, Duration | 550 | 14 → 11 | 70 | Heroes only: 50 → 150 damage and a 2 s tether. Still within 7 m at the end: 50% of the damage again and a 1 s stun. 22 m/s, 9 m. |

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
| Leap Slam | Melee leap, point (6 m) | Melee, Area, Movement | 500 | 12 → 9 | 60 → 70 | Leap in 0.4 s, then 80 → 220 damage in 2.5 m and a 30% slow for 1.5 s. |
| Whirl | Aura, instant | Melee, Area, Duration | 450 | 9 → 7 | 45 → 60 | 1.5 s of spinning while moving: 3 hits of 35 → 87 to everything within 2.5 m. No type effect. |
| Latch | Projectile, point | Projectile, Melee, Movement | 500 | 14 → 11 | 60 | 60 → 160 damage to the first enemy hit, and pulls the caster to it; a hero is stunned 0.5 s on arrival. 26 m/s, 8 m. |
| Reap | Melee cone, point | Melee, Area | 550 | 10 → 7 | 50 → 65 | 90 → 230 damage in a 90° cone, 3 m. Killing an enemy hero resets its cooldown; killing anything else gives 30% of it back. |
| Spiked Guard | Buff, instant | Duration | 450 | 16 → 12 | 60 | For 4 s: 15% less damage taken, and each enemy attack on the caster takes 20 → 52 damage back. No type effect. |
| Dread | Fear, instant | Melee, Area | 600 | 18 → 14 | 80 | Enemies within 3.5 m take 40 → 120 damage and flee for 1 / 1.1 / 1.2 / 1.3 / 1.5 s (no attacks or spells). |

### Any range

| Spell | Type and targeting | Tags | Price | Cooldown | Mana | What it does |
|---|---|---|---|---|---|---|
| Mending Wave | Projectile, point | Projectile, Ally | 500 | 10 → 8 | 70 → 90 | A wide (2 m) wave that passes through everything, 16 m/s, 12 m: 50 → 150 damage to enemies, heals allied heroes it passes for 60 → 160. |
| Ward | Shield, ally (8 m) | Ally, Duration | 500 | 12 → 9 | 60 → 80 | A shield of 80 → 240 for 3 s. When it breaks or runs out, enemies within 2.5 m take half its size. No type effect. |
| Rally | Rally, instant | Ally, Duration, Area | 450 | 20 → 16 | 80 | The caster and allied heroes within 7 m: +30% move speed fading over 2.5 s, +20% → +40% attack speed for 4 s. |
| Empower | Empower, instant | Duration | 500 | 14 → 10 | 50 | For 5 s: +20% attack speed, attacks deal 20 → 60 more damage of the hero's type, and every 3rd one splashes within 2 m. |
| Vanish | Stealth, instant | Movement, Duration | 600 | 24 → 18 | 70 | Invisible to enemies for 3 → 4 s, 25% faster. The first hit after it ends by attacking or casting deals 30% more and slows 40% for 1.5 s. |
| Blink | Blink, point (6 m) | Movement | 500 | 16 → 12 | 50 | Teleport up to 6 m toward the click, at once, over walls if the spot is walkable. |
| Purify | Cleanse, instant | Movement | 500 | 24 → 16 | 50 | Castable while stunned, hexed, feared, taunted, silenced or rooted: cleanses the caster, then Unstoppable 1 s and 20% faster for 1.5 s. |
| Lifeline | Heal over time, ally (8 m) | Ally, Duration | 450 | 12 → 9 | 60 → 80 | 100 → 260 over 4 s, a heal a second, each doubled while the hero is below 40% health. |
| Soul Link | Link, allied hero (8 m) | Ally, Duration | 500 | 18 → 14 | 70 | 4 s: 30% of the damage enemies deal the ally goes to the caster. Breaks past 10 m; held to the end, both heal 40 → 120. |
| Sentry | Ward, point (6 m) | Duration | 300 | 30 → 20 | 25 | A ward for 60 → 100 s: sight in 7 m, reveals stealth and traps within 4 m, dies to 2 enemy attacks. 2 at a time. |
| Blinding Flash | Burst, point (7 m) | Area, Duration | 500 | 14 → 10 | 60 | After 0.25 s, 40 → 120 damage in 3 m and a blind of 2 / 2.25 / 2.5 / 2.75 / 3 s: their attacks miss. |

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
| Seeker | Flame Wisp | Frost Wisp | Firefly | Ball Lightning | Tracking Shot | Wind Wisp |
| Glaive | Sun Disc | Ice Disc | Briar Ring | Arc Disc | Glaive | Gale Disc |
| Barrage | Ember Barrage | Hail Barrage | Thorn Spray | Spark Barrage | Rapid Fire | Gust Barrage |
| Surge | Flame Surge | Frost Surge | Spore Surge | Static Surge | Force Wave | Gale Surge |
| Wither | Ashfall | Numbing Frost | Wither | Nerve Shock | Rust Cloud | Stifle |
| Null Field | Smother | Still Frost | Hushing Spores | Null Field | Dampening Field | Vacuum |
| Hex | Salamander Hex | Snowhare Hex | Toad Hex | Moth Hex | Rat Hex | Sparrow Hex |
| Leash | Burning Leash | Frost Leash | Vine Leash | Static Leash | Chain Leash | Wind Leash |
| Rend | Searing Cut | Rime Cut | Thorn Rake | Shock Slash | Rend | Razor Wind |
| Sunder | Magma Slam | Glacier Slam | Earthsplitter | Thunder Slam | Sunder | Sky Hammer |
| Charge | Blazing Charge | Frost Rush | Stampede | Thunder Rush | Charge | Gale Rush |
| Challenge | Ember Roar | Frost Roar | Wild Roar | Thunder Roar | Challenge | Howling Gale |
| Shadowstep | Flame Step | Frost Step | Thicket Step | Blink Strike | Shadowstep | Wind Step |
| Riposte | Ember Parry | Ice Parry | Bark Parry | Static Parry | Riposte | Wind Parry |
| Drain Strike | Cinder Drain | Frost Siphon | Life Drain | Siphon Strike | Bloodletting | Breath Thief |
| Leap Slam | Flame Drop | Ice Drop | Root Drop | Thunder Drop | Leap Slam | Sky Drop |
| Whirl | Blaze Spin | Frost Spin | Thorn Spin | Static Spin | Whirl | Gale Spin |
| Latch | Flare Latch | Ice Latch | Vine Latch | Arc Latch | Latch | Wind Latch |
| Reap | Ember Reap | Frost Reap | Harvest | Storm Reap | Reap | Wind Reap |
| Spiked Guard | Ember Armor | Rime Armor | Thorn Armor | Static Armor | Spiked Guard | Gale Guard |
| Dread | Dread Flame | Chilling Dread | Panic Spores | Shock Dread | Dread | Terror Gale |
| Mending Wave | Phoenix Wave | Tidal Mend | Verdant Wave | Galvanic Wave | Mending Wave | Zephyr |
| Ward | Flame Ward | Ice Barrier | Barkskin | Static Shield | Iron Ward | Wind Ward |
| Rally | Battle Fervor | Cold Resolve | Wild Call | Overcharge | Rally | Fair Winds |
| Empower | Flaming Edge | Frost Edge | Venom Edge | Charged Edge | Keen Edge | Wind Edge |
| Vanish | Smokescreen | Frost Mist | Camouflage | Flicker | Vanish | Fade |
| Blink | Flame Blink | Ice Blink | Leaf Blink | Arc Blink | Blink | Wind Blink |
| Purify | Cleansing Fire | Clear Ice | Purify | Discharge | Shake Off | Clear Wind |
| Lifeline | Kindle | Soothing Frost | Regrowth | Vital Spark | Field Dressing | Breath of Life |
| Soul Link | Flame Pact | Frost Pact | Root Pact | Arc Link | Iron Pact | Wind Pact |
| Sentry | Watchfire | Ice Eye | Watchful Sapling | Static Sensor | Sentry | Wind Chime |
| Blinding Flash | Blinding Flare | Snow Blind | Pollen Cloud | Arc Flash | Sand Toss | Dust Devil |
