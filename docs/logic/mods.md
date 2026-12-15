# Mods

The 60 support mods bought in the shop (the first 30, and content round 2's 30, game#106) and socketed into a spell slot. A mod changes the spell in its slot: its cost, its shape, its hits, or what happens after the cast. This page covers sockets, how mods add up, where each one acts, their numbers, and which spells each one fits. The spells are on [spells.md](spells.md).

**Source files:** `Assets/_Project/Editor/GameBuilder.Mods.cs` (the first 30 and their numbers), `GameBuilder.Mods2.cs` (round 2's); in `Assets/_Project/Scripts/`: `Abilities/ModDefinition.cs` (`Supports`, `Apply`), `Abilities/SpellModifiers.cs` (also `SpellTraits`, `CastLedger`), `Abilities/AbilityCaster.cs` (sockets, `BuildModifiers`, `TryCast`, `AfterCast`), `Abilities/SpellHit.cs`, `Abilities/SpellArea.cs`, `Abilities/SpellProjectile.cs`, `Abilities/AllyMods.cs`, `Abilities/ChargedSpell.cs`, `Abilities/BarrageSpell.cs`, `Abilities/HorizonShotSpell.cs`, `Statuses/Channel.cs` (Nimble, Focused), `Statuses/Wither.cs`, `Statuses/Contagion.cs`, `Statuses/Shred.cs`, `Statuses/CrowdControl.cs` (`LightCleanse`), `Abilities/Trap.cs` (`Rig`), `Statuses/Affliction.cs`, `Burning.cs`, `Unit.cs` (`Cull`, shields under Shieldbreaker)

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
    X -->|yes| XT{"And has the spell none of the traits it excludes?<br/>(Rebound: not Seeker or Glaive; Relentless: not Reap;<br/>Return: not a spell with its own recast;<br/>Twin: not a spell with charges)"}
    XT -->|no| OFF
    XT -->|yes| D{"Does the mod need a spell that deals damage,<br/>and the spell deals none?<br/>(buffs, shields, stealth, taunts)"}
    D -->|yes| OFF
    D -->|no| P{"Does it need a spell cast at a point,<br/>and the spell isn't? (Echo)"}
    P -->|yes| OFF
    P -->|no| TR{"Does it need a cone, an area that lands<br/>after a warning, a heal, a shield, damage over time, crowd control<br/>or a dash, and the spell doesn't do that?<br/>(Wide Arc, Primed, Rigged, Overflow, Cleansing,<br/>Contagion, Binding, Unstoppable, Return)"}
    TR -->|yes| OFF
    TR -->|no| H{"Does it act on direct hits,<br/>and the spell has none?<br/>(zones, auras, storm clouds)"}
    H -->|yes| OFF
    H -->|no| ON["Active"]
```

A mod acts on direct hits when it has a hit rider or a target bonus: Echo, Shockwave, Implosion, Brutal, Rupture, Sweep, Bloodthirst, Infused, Finisher, Opener, Duelist, Crippling, Concussive, Weakening, Detonate, Farshot, Epicentre, Aftermath, Follow-through, Marking, Culling, Mana Leech, Shieldbreaker, Relentless, Withering, Contagion, Pinning, Exploit and Shred.

**Traits** are what a spell does beyond its tags (`AbilityDefinition.Traits`): **Area hits** (its area hits go through `SpellArea` or do the same: Eruption, Vortex, Wither, Null Field, Blinding Flash, Surge, Dread, Riposte and the melee spells; Epicentre and Aftermath need it), **Cone** (Rend, Reap, Surge and the heroes' melee cones), **Delayed area** (the Burst spells: Eruption, Vortex, Wither, Null Field, Blinding Flash, and heroes' bursts), **Heals** (Mending Wave, Lifeline, Soul Link, and heroes' heals), **Homes** (Seeker), **Returns** (Glaive), **Kill reset** (Reap), **Damage over time** (its own: Blight's curse, Rend's bleeds), **Shields** (Ward, and heroes' shields), **Controls** (its own crowd control, slows included: Eruption, Snare, Vortex, Null Field, Hex, Leash, Sunder, Charge, Challenge, Riposte, Leap Slam, Latch, Dread, Blinding Flash, and heroes' spells), **Moves** (moves the caster: Charge, Shadowstep, Leap Slam, Latch, Blink, and heroes' dashes, leaps and swaps), **Recasts** (opens a recast of its own: Frostcut, Storm Hammer). The **Channel** tag marks spells you channel or hold: Barrage, Surge, and Sable's Long Draw and Horizon Shot. A spell that deals no damage (Hex) takes no damage mods.

## How mods add up

On every cast, `BuildModifiers` starts from the hero's own numbers, then applies each active mod in socket order:

- **From the hero first:** the passive's extra projectiles, the spell damage from items and talents, and in R the ascension's ultimate damage and area.
- **Multiplied:** damage and area size. Volley (×0.8) with Heavy Shot (×1.3) deals ×1.04. Primed's ×1.35 is a damage multiplier too.
- **Added up:** extra projectiles, forks, chain jumps, projectile speed, distance and size, reach, push and pull, the target bonuses, the type effect's strength, bleed, lifesteal, sweep, cooldown and mana changes, after-cast effects, duration and healing; Detonate, Farshot, Epicentre, Primed's delay, Wide Arc's degrees, Follow-through, Mana Leech, Shieldbreaker, Hastening, Overflow, Exploit and Binding.
- **The strongest one counts:** the slow, stun and weaken from Crippling, Concussive and Weakening; Aftermath's slow, Marking's seconds, Culling's threshold, Shred's amount, the lengths of Rigged, Pinning, Unstoppable and Return.
- **Once per cast:** Mana Leech gives mana back on the cast's first hit on a hero only, and Follow-through arms the next attack with the cast's biggest hit so far (`CastLedger`, shared by the cast's hits and its Echo).
- **Costs:** mana × (1 + the mana changes), at least 0. Cooldown × (1 + the cooldown changes), at least 10% of it.

## Where mods act

```mermaid
flowchart TD
    B["The cast: BuildModifiers adds up the active mods"] --> COST["Its cost: Efficient (mana),<br/>Quickened, Concussive, Binding and Twin (cooldown),<br/>Twin: a charge instead of the cooldown"]
    COST --> BUILD["The spell: damage × every multiplier<br/>(Volley, Pierce, Heavy Shot, Expanse, Concentrate,<br/>Brutal, Infused, Quickened, Primed), its shape<br/>(Volley, Pierce, Velocity, Heavy Shot, Expanse,<br/>Concentrate, Reach, Wide Arc), when it lands (Primed),<br/>how long it lasts (Prolonged), its heals and shields<br/>(Bolstering, Sanctuary, Hastening, Overflow),<br/>its channel or charge (Nimble, Quickdraw, Focused),<br/>its crowd control (Binding)"]
    BUILD -->|"Rigged: a hidden trap, up to 20 s,<br/>until an enemy hero steps on it"| AREA
    BUILD --> AREA["An area hit (SpellArea): Epicentre on the inner 40%,<br/>then Aftermath leaves slowing ground"]
    AREA --> HIT
    BUILD --> HIT["Each direct hit (SpellHit)"]
    HIT --> PRE["Before the damage: Finisher, Opener, Duelist,<br/>Farshot (projectiles), Exploit, and Physical's bonus (twice with Infused)"]
    PRE --> DMG["The damage (Shieldbreaker: shields take double)"]
    DMG --> POST["After it: the type effect (twice as strong with Infused,<br/>none with Brutal), then Bloodthirst, Sweep, Mana Leech,<br/>Follow-through, and if the target lives: Culling,<br/>Marking, Withering, Contagion, Shred, Pinning,<br/>Shockwave or Implosion,<br/>Crippling, Concussive, Weakening, Rupture;<br/>if it died: Relentless"]
    HIT --> PROJ["A projectile's first hit: Fork, Chain, Detonate"]
    BUILD --> FLY["A projectile in flight: Guided turns it,<br/>Rebound brings it back from its range"]
    B --> AFTER["After the cast: Unstoppable, Return's recast,<br/>Momentum, Evasive, then Echo 0.8 s later<br/>(with Rigged: 0.8 s after the trap goes off)"]
    BUILD --> ALLY["Each ally healed, shielded or buffed:<br/>Cleansing, Sanctuary, Hastening"]
```

- **Only direct hits get the riders.** Zone ticks, curses, bleeds, chain jumps, sweeps and splashes deal damage only, so no mod triggers another (see [damage.md](damage.md#from-a-hit-to-lost-health)).
- **Fork:** the two new projectiles hit like the first (same damage, mods and riders) but don't fork again. Each one's own first hit counts as a first hit too, so with Chain every fork also chains, and Fork on Hook pulls each enemy a fork hits.
- **Chain:** each jump deals 50% of the projectile's damage to the nearest enemy not yet struck within 5 m of the previous one, with no type effect or riders.
- **Echo:** 0.8 s after the cast, the spell runs again at the same point for 50% of its damage, unless the caster is stunned or dead by then. The echo doesn't echo again or repeat Momentum and Evasive.
- **Detonate:** on a projectile's first hit, everything else within 2 m of the target (not already in the projectile's own explosion) takes 40% of the hit, damage only. It does nothing on a projectile with Pierce.
- **Farshot:** adds up to 30% to the damage by the distance flown, full at the projectile's range; on Lance it adds to Lance's own 40%.
- **Epicentre:** in a circle, enemies within 40% of the radius from the centre; in a cone, within 40% of its reach from the caster; in a line, within the middle 40% of its width.
- **Primed:** the warning circle stays 0.5 s longer (Eruption lands after 1.3 s instead of 0.8 s) and the hit is ×1.35.
- **Aftermath:** a slowing zone (25%, 2 s) where the area hit: the circle itself, half the cone's reach in front of the caster, or a row of circles along a line. It slows enemies only while they stand in it.
- **Wide Arc:** +40° to a cone (Rend 60° → 100°); a full circle stays one.
- **Follow-through:** the caster's next attack within 3 s adds 25% of the spell's biggest hit as a separate hit of the spell's type (like Shadowstep's), with no riders.
- **Marking:** a hero hit is seen by the caster's team for 3 s through fog and brush, like Kael's Hunter's Mark but without its +12% damage or its stun bonus (`Mark.IsHuntedBy` is Kael's own mark only).
- **Culling:** after the damage and the type effect, an enemy hero left below 6% of its max health dies at once (`Unit.Cull`), credited to the caster. Second Bloom can still save it.
- **Shieldbreaker:** while the spell's hit is dealt, shields (`Shield`: Ward, Purifying Bloom, Petal Storm, Overflow…) take twice the damage; parries and other absorbers don't.
- **Hastening and Sanctuary** act on every ally the spell heals, shields or buffs, the caster included (`AllyMods.Touched`): Mending Wave, Ward, Rally, Lifeline, Soul Link, and heroes' ally spells.
- **Overflow:** a heal past full health (Mending Wave, each Lifeline heal, Soul Link's end heal) gives the rest as a shield for 3 s, up to 30% of that heal, unless the ally already has a bigger shield.
- **Rebound:** a projectile that reaches its range without being stopped (it missed, or Pierce) turns back to where the caster is now and hits on the way for 50%. That hit keeps the spell's own effects (stun, pull, riders) but doesn't fork, chain or detonate. Not on Seeker or Glaive, which already follow or return.
- **Guided:** each frame a projectile turns up to 60° a second toward the nearest visible enemy within 60° ahead and the distance it has left. The game server sends the turn rate, so clients' projectiles curve the same way.
- **Relentless:** when a hit of the spell kills an enemy hero, 50% of the spell's cooldown comes back (10% for anything else), at most 50% per cast. Not on Reap, which already resets.
- **Nimble, Quickdraw, Focused** (Channel spells): Nimble lets the caster walk at 60% speed through Barrage and Horizon Shot (the shot still fires down the line shown, from where the aim began), and halves Surge's and Long Draw's slow while holding. Quickdraw makes Barrage's bolts, Horizon Shot's aim and the charges 30% faster (Barrage fires its 6 bolts in 0.84 s; Surge charges in 0.84 s; the charge bar follows it on every client). Focused keeps the channel or hold going through stuns and hexes, and the caster takes 15% less damage meanwhile.
- **Withering:** hits wither for 3 s: 30% less from heals, shields and lifesteal. With the Wither spell's 50% the stronger one counts while both run.
- **Contagion:** a hit tags the enemy for 10 s; if it dies meanwhile, the caster's damage over time on it (curses, bleeds, burns) jumps with its remaining time and stack limit to the nearest enemy of the caster within 4 m (creeps included). Blight, which already spreads within 5 m, reaches 8 m.
- **Rigged:** nothing lands at the cast. The spot hides a trap (armed after 0.5 s, seen by enemies only from close up, like Ottar's) that goes off at once when an enemy hero steps on it, for up to 20 s. One per spell: casting again moves it. Primed still adds its 0.5 s wait after the trigger, and Echo repeats the area 0.8 s after it went off.
- **Pinning:** a hit on an enemy that was already slowed or chilled before it (not by the same hit) roots it 0.75 s. The same enemy can be pinned once every 5 s, whoever pins it; an Unstoppable one isn't, and can be pinned as soon as it wears off.
- **Exploit:** +25% to enemies under crowd control: stunned, rooted, silenced, taunted, hexed, feared, blinded (`CrowdControl.HasCrowdControl`). Slows don't count.
- **Shred:** a hit takes 10 points off a hero's resistance to the hit's damage type for 4 s, two stacks at most (shared by everyone who shreds it). Resistances can go below 0. Each hit renews the stacks and counts from the next hit on. The cleanse removes it.
- **Binding:** the spell's own crowd control lasts 25% longer, slows included. Crippling's slow, Concussive's stun and the damage type's effect don't, and neither does Leash's 2 s tether (its stun does).
- **Unstoppable:** from the cast until 0.5 s after the dash or leap ends, or just 0.5 s after a teleport. Latch is covered from the moment its line hits and pulls the caster. Being pushed or pulled by someone else doesn't count.
- **Return:** for 2.5 s after the cast, an afterimage marks where it started, and casting again snaps the caster back there. The cooldown starts when the window closes (it's as long as ever).
- **Twin:** the spell holds 2 charges, each recharging on its own for 1.3 × the cooldown, with the usual 0.4 s between casts. Relentless takes its share off the charge just spent. **With Return**, the key casts the second charge while there is one, and the window moves to where that cast started; with no charge left, the key returns.
- **Cleansing:** each ally the spell heals, shields or buffs loses slows, roots, Chill, burns and damage over time, before the heal. Stuns, silences and the rest stay (that's Purify).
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
| **Round 2: projectile** | | | |
| Detonate | 550 | projectile spells that deal damage | The first hit also blasts everything else within 2 m for 40% (not with Pierce) |
| Farshot | 450 | projectile spells that deal damage | Up to 30% more damage by the distance flown |
| **Round 2: area** | | | |
| Epicentre | 350 | area spells that hit | +30% damage to enemies in the inner 40% |
| Primed | 350 | area spells that land after a warning | Lands 0.5 s later, ×1.35 damage |
| Aftermath | 450 | area spells that hit | The ground it hit slows enemies 25% for 2 s |
| **Round 2: melee** | | | |
| Wide Arc | 350 | cone spells | Cones 40° wider |
| Follow-through | 450 | melee spells that deal damage | The next attack within 3 s adds 25% of the spell's hit |
| **Round 2: any damaging spell** | | | |
| Marking | 450 | spells that hit | Heroes hit are revealed to your team for 3 s |
| Culling | 550 | spells that hit | A hit leaving an enemy hero below 6% health kills it |
| Mana Leech | 350 | spells that hit | The first hit on a hero gives back 4% of your max mana |
| Shieldbreaker | 450 | spells that hit | Double damage to shields |
| **Round 2: ally** | | | |
| Hastening | 350 | heals, shields and buffs on allies | Allies you heal, shield or buff move 25% faster for 2 s |
| Overflow | 450 | heals | Healing past full health becomes a shield (up to 30% of the heal) for 3 s |
| Rebound | 550 | projectile spells, not Seeker or Glaive | At its range a projectile flies back to you, hitting for 50% |
| Guided | 450 | projectile spells, not Seeker | Projectiles curve toward the nearest enemy ahead (60° a second) |
| Relentless | 450 | melee spells that deal damage, not Reap | A kill gives back 50% of the cooldown (10% for a creep) |
| Withering | 450 | spells that hit | Hits wither for 3 s: 30% less from heals and shields |
| Contagion | 450 | spells with damage over time | When the target dies, your damage over time on it jumps 4 m on |
| Rigged | 550 | area spells that land after a warning | A hidden trap for 20 s that goes off when an enemy hero steps on it |
| Pinning | 450 | spells that hit | Hits on a slowed enemy root it 0.75 s (once per enemy every 5 s) |
| Exploit | 450 | spells that hit | +25% damage to enemies under crowd control (not slows) |
| Shred | 550 | spells that hit | Hits take 10 off a hero's resistance to their type for 4 s (two stacks) |
| Cleansing | 450 | heals and shields | Also remove slows, roots, Chill and damage over time |
| **Round 2: crowd control and movement** | | | |
| Binding | 550 | spells with crowd control | Their crowd control lasts 25% longer, +10% cooldown |
| Unstoppable | 550 | dashes, leaps and teleports | Unstoppable while moving and 0.5 s after |
| Return | 550 | dashes, leaps and teleports without a recast | Cast again within 2.5 s to snap back |
| Twin | 550 | movement spells without charges | 2 charges, +30% recharge time |
| **Round 2: channel** | | | |
| Nimble | 350 | channel spells | Move at 60% speed while channelling or holding |
| Quickdraw | 350 | channel spells | Channels, aims and charges 30% faster |
| Focused | 650 | channel spells | Crowd control can't stop the channel; 15% less damage taken meanwhile |

The target bonuses (Finisher, Opener, Duelist) add up with each other before multiplying the hit. While `GameBuilder.TestPrices` is on, every item in the shop costs 1.

## Which mods fit which shop spells

Worked out from the mods' rules and the spells' tags, damage and targeting, as `ModDefinition.Supports` checks them.

| Mod | Spells | Which |
|---|---|---|
| Volley, Fork, Pierce, Chain, Velocity, Heavy Shot, Detonate, Farshot | 12 | Bolt, Lance, Blight, Snare, Hook, Seeker, Glaive, Barrage, Hex, Leash, Latch, Mending Wave (Detonate and Farshot: not Hex, which deals no damage, so 11) |
| Expanse | 16 | Eruption, Miasma, Vortex, Surge, Wither, Null Field, Rend, Sunder, Challenge, Riposte, Leap Slam, Whirl, Reap, Dread, Rally, Blinding Flash |
| Concentrate | 14 | the same but Challenge and Rally |
| Shockwave, Implosion, Epicentre, Aftermath | 12 | Eruption, Vortex, Surge, Wither, Null Field, Rend, Sunder, Riposte, Leap Slam, Reap, Dread, Blinding Flash |
| Echo | 9 | Eruption, Vortex, Wither, Null Field, Rend, Sunder, Leap Slam, Reap, Blinding Flash |
| Primed, Rigged | 5 | Eruption, Vortex, Wither, Null Field, Blinding Flash |
| Brutal, Rupture, Bloodthirst, Follow-through | 10 | Rend, Sunder, Charge, Shadowstep, Riposte, Drain Strike, Leap Slam, Latch, Reap, Dread |
| Reach | 8 | Rend, Sunder, Challenge, Riposte, Leap Slam, Whirl, Reap, Dread |
| Sweep | 4 | Charge, Shadowstep, Drain Strike, Latch |
| Wide Arc | 3 | Surge, Rend, Reap |
| Infused, Finisher, Opener, Duelist, Crippling, Concussive, Weakening, Marking, Culling, Mana Leech, Shieldbreaker, Pinning, Exploit, Shred | 26 | every spell that hits: all but Miasma, Hex, Challenge, Whirl, Spiked Guard, Ward, Rally, Empower, Vanish, Blink, Purify, Lifeline, Soul Link and Sentry |
| Quickened, Efficient, Momentum | 40 | all |
| Prolonged | 17 | Blight, Miasma, Barrage, Wither, Leash, Rend, Challenge, Whirl, Spiked Guard, Ward, Rally, Empower, Vanish, Lifeline, Soul Link, Sentry, Blinding Flash |
| Evasive, Twin | 7 | Charge, Shadowstep, Leap Slam, Latch, Vanish, Blink, Purify (Twin also fits the heroes' movement spells and ultimates that have no charges) |
| Unstoppable, Return | 5 | Charge, Shadowstep, Leap Slam, Latch, Blink |
| Binding | 14 | Eruption, Snare, Vortex, Null Field, Hex, Leash, Sunder, Charge, Challenge, Riposte, Leap Slam, Latch, Dread, Blinding Flash |
| Cleansing | 4 | Mending Wave, Ward, Lifeline, Soul Link |
| Bolstering, Sanctuary, Hastening | 5 | Mending Wave, Ward, Rally, Lifeline, Soul Link |
| Overflow | 3 | Mending Wave, Lifeline, Soul Link |
| Rebound | 10 | the projectile spells but Seeker and Glaive |
| Guided | 11 | the projectile spells but Seeker |
| Relentless | 9 | Rend, Sunder, Charge, Shadowstep, Riposte, Drain Strike, Leap Slam, Latch, Dread |
| Withering | 26 | every spell that hits (as Infused) |
| Contagion | 2 | Blight, Rend |
| Nimble, Quickdraw, Focused | 2 | Barrage, Surge (and Sable's Long Draw and Horizon Shot, not sold) |

- **Most mods:** Latch (39 of 60), Leap Slam (36), Rend (34) and Mending Wave (33).
- **Fewest:** Spiked Guard, Empower and Sentry (4 each), then Purify (5), Miasma and Vanish (6).
- **Fits but does nothing:** Bolstering and Sanctuary fit Rally through its Ally tag, but Rally neither heals nor shields, so they have no effect on it (Hastening does: Rally is a buff on allies).
