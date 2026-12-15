# Damage

How a hit becomes lost health: the damage types, the bonuses and reductions in between, and what a death pays out.

**Source files:** `Assets/_Project/Scripts/Unit.cs` (`ApplyDamage`), `DamageTypes.cs`, `Abilities/SpellHit.cs`, `Abilities/TypeEffects.cs`, `Abilities/SpellModifiers.cs`, `Heroes/BulwarkPassive.cs`, `Statuses/SoulLink.cs`, `Statuses/Blind.cs`, `Heroes/SentryWard.cs`, `Heroes/ColdFrontPassive.cs`, `Heroes/BurnoutPassive.cs`, `Statuses/Shield.cs`, `Statuses/Parry.cs`, `Statuses/Blessing.cs`, `HeroProgression.cs`, `GameManager.cs`

## Damage types

Spells and ultimates have one of six damage types. Auto attacks, creeps and towers deal untyped damage (`None`). Each type is strong against the next one in the cycle and weak against the one before it.

```mermaid
flowchart LR
    Fire -->|strong vs| Frost
    Frost -->|strong vs| Nature
    Nature -->|strong vs| Lightning
    Lightning -->|strong vs| Physical
    Physical -->|strong vs| Air
    Air -->|strong vs| Fire
```

The matchup compares the hit's type with the victim's **base type** (heroes only, from `HeroDefinition`):

| Hit vs victim's base type | Multiplier |
|---|---|
| Strong against it | ×1.1 |
| Weak against it | ×0.9 |
| Anything else, or either side untyped | ×1.0 |

An adaptive spell takes its caster's base type (`AbilityCaster.DamageTypeOf`).

## From a hit to lost health

Every source of damage ends in `Unit.TakeDamage` → `ApplyDamage`. Direct spell hits go through `SpellHit.Deal` first, which adds the per-target bonuses and, after the damage, the type effect and the mods' riders.

```mermaid
flowchart TD
    A["Auto attack, tower, creep<br/>(untyped)"] --> BL{"Attacker blinded?"}
    BL -- yes --> MS(["A miss: no damage, nothing lands,<br/>'miss' shows instead of a number"])
    BL -- no --> TD
    S["Direct spell hit<br/>SpellHit.Deal"] --> SM["× SpellHit.Multiplier<br/>Physical type effect: +15% below 40% health<br/>mods: vs heroes / vs non-heroes,<br/>low-health / high-health bonus<br/>× Cold Front (Mirela: +10% next to her ice)<br/>× Burnout (Varga: +0.3% per Fervor)"]
    SM --> TD
    O["Burn and bleed ticks, zones,<br/>Lightning arcs, sweeps"] --> TD

    TD["Unit.TakeDamage(amount, source, type)"] --> T1{"Target alive and not<br/>protected by towers?<br/>Not a game-server client?"}
    T1 -- no --> X1(["Ignored"])
    T1 -- yes --> T2["× the source's outgoing modifiers<br/>(passives, IOutgoingDamageModifier)"]
    T2 --> T3{"Victim is a hero hit by an enemy,<br/>with a Bulwark ally in range?"}
    T3 -- yes --> T3a["Bulwark ally takes part of it<br/>(TakeSharedDamage, no second share)"]
    T3 -- no --> T3b
    T3a --> T3b{"Soul Link on the victim?"}
    T3b -- yes --> T3c["The linker takes 30% of what's left<br/>(TakeSharedDamage)"]
    T3b -- no --> T4
    T3c --> T4["× matchup (0.9 / 1.0 / 1.1)<br/>× (1 − resistance to the type, less what Shred took)<br/>× incomingDamageMultiplier"]
    T4 --> T5["Remember the enemy hero for assists<br/>(a turret counts for its owner)"]
    T5 --> T6["Absorbers, newest first:<br/>shields (twice the damage from a spell<br/>with Shieldbreaker), parry, a Sentry ward<br/>(only its own hit counting gets through)"]
    T6 --> T7{"Anything left?"}
    T7 -- no --> X2(["Fully absorbed"])
    T7 -- yes --> T8{"Would it kill?"}
    T8 -- yes --> T8a["Blessing (Second Bloom)<br/>may save the unit"]
    T8 -- no --> T9
    T8a --> T9["Health −= amount<br/>AnyDamaged + damage number<br/>(the server sends it to clients)"]
    T9 --> T10{"Health = 0?"}
    T10 -- yes --> D(["Die: killer = last hitter<br/>(see Deaths below)"])
    T10 -- no --> AF

    S -.after the damage.-> AF["SpellHit.After: type effect<br/>and mod riders (direct hits only)"]
```

Only direct hits trigger type effects and mod riders. Damage over time, ground zones, arcs and sweeps don't, so no effect can trigger another.

### Type effects (spells with `typeEffects` on)

| Type | Effect after a direct hit |
|---|---|
| Fire | Burns for 20% of the hit over 3 s |
| Frost | Slows 15% for 1.5 s |
| Nature | Heals the caster for 8% of the hit |
| Lightning | Arcs to the closest other enemy within 4 m for 20% of the hit |
| Physical | +15% damage to targets below 40% health (applied before the hit) |
| Air | Pushes the target 1 m away |

The Infused mod scales these (`1 + typeEffectBonus`).

### Mod riders (after a direct hit, in this order)

Lifesteal → sweep (part of the hit to enemies near the target) → if the target is still alive: knockback or pull, slow, stun, weaken, bleed (Physical damage over time, up to 3 stacks).

## Deaths

```mermaid
flowchart TD
    D["Unit dies<br/>Unit.AnyDied(victim, killer)"] --> G{"Victim is a core?"}
    G -- yes --> GE(["GameManager ends the match:<br/>the other team wins"])
    D --> H["Each hero's HeroProgression"]
    H --> H1{"Victim is this hero?"}
    H1 -- yes --> H1a(["Deaths +1"])
    H1 -- no --> H2{"Someone else killed an enemy hero<br/>this hero hit in the last 10 s?"}
    H2 -- yes --> H2a(["Assists +1"])
    H2 -- no --> H3{"This hero landed the last hit?"}
    H3 -- no --> H3x(["Nothing"])
    H3 -- yes --> H4["Creep: CS +1 · Hero: kills +1<br/>+ the victim's gold and XP bounty"]
    H4 --> H5["XP over the threshold → level up:<br/>+80 health, +30 mana, +3 attack damage,<br/>a skill point (or an ascension choice)"]
    D --> OB(["Objectives listen to their own unit's death:<br/>see objectives.md"])
```

XP to go from level N to N+1 is `280 + 100 × (N − 1)`, up to level 18. Every hero also earns 1 gold per second, dead or alive.
