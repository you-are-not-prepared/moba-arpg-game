# Casting a spell

From a key press to the spell's effect: targeting, the checks, mana and cooldowns, and how it works on the game server.

**Source files:** `Assets/_Project/Scripts/HeroController.cs` (`BeginCast`, `QueueCast`, `UpdatePendingCast`, `OrderCast`, `ReleaseCast`), `Abilities/AbilityCaster.cs` (`GetCastBlock`, `TryCast`, `BuildModifiers`, `AfterCast`), `Net/NetworkHero.cs` (`SendCast`, `CastServerRpc`, synced mana and cooldowns), `Net/NetworkMatch.cs` (spell visuals for clients)

## Input to cast

```mermaid
flowchart TD
    K["Q / W / E / R pressed,<br/>or a HUD slot clicked"] --> B{"GetCastBlock = None?"}
    B -- no --> X(["Nothing happens"])
    B -- yes --> T{"Targeting?"}
    T -- Instant --> I["Cast at the hero's position<br/>(an open recast: at the cursor)"]
    T -- "Point / Unit,<br/>quick cast on (key press)" --> QC["Target under the cursor:<br/>a valid unit, else the ground"]
    T -- "Point / Unit,<br/>normal" --> TM["Targeting mode:<br/>range indicator until a click"]
    TM --> QC
    QC --> Q["QueueCast"]

    I --> ON{"Connected to a<br/>game server?"}
    Q --> ON
    ON -- "yes" --> SRV(["SendCast → the server<br/>(see On the game server)"])
    ON -- "no (offline)" --> P

    P["Pending cast"] --> P1{"Unit spell: target still valid<br/>and visible?"}
    P1 -- no --> PX(["Cast dropped"])
    P1 -- yes --> P2{"In cast range?<br/>(units: edge to edge)"}
    P2 -- no --> P3["Walk toward the point / target"] --> P1
    P2 -- yes --> TC(["TryCast"])

    KU["Key up, hold-to-charge spell<br/>(Long Draw)"] --> KR{"Its recast open?"}
    KR -- yes --> KC["Cast the slot again at<br/>the ground under the cursor"] --> ON
    KR -- "no, on a game server" --> KW["Wait up to 1 s for the<br/>server's recast to arrive"] --> KC
    KR -- "no, offline" --> KX(["Nothing"])
```

**Hold to charge** (`AbilityDefinition.HoldToCharge`, Sable's Long Draw): the key press casts the spell, which opens its recast; the key release casts the recast at the cursor (`HeroController.ReleaseCast`).

Bots use the same path through `HeroController.OrderCast`: instant spells cast at once (an open recast gets the aim point), the rest become a pending cast.

**Breaking free:** while stunned, feared or taunted, `HeroController` ignores the keys except for a spell with `CastWhileDisabled` (Purify); bots cast it when held near an enemy hero.

**Aimed channels** (Barrage: `AbilityDefinition.AimSeconds` above 0) keep reading the cursor after the cast: `HeroController.UpdateAim` puts it in `AbilityCaster.Aim` every frame offline, or sends it to the game server 10 times a second (`NetworkHero.SendAim`, unreliable; the server drops points that aren't finite and pulls them within 60 m of the hero), until the channel is over. Bots set the aim to the hero they fight.

## What can block a cast

`AbilityCaster.GetCastBlock` checks in this order; the first that applies blocks the cast:

```mermaid
flowchart LR
    A[Dead] --> BF{{"Purify (CastWhileDisabled)<br/>skips Stunned, Hexed, Feared,<br/>Taunted, Silenced and Rooted"}} --> B[Stunned] --> HX["Hexed"] --> FE["Feared"] --> C["Channeling, or riding<br/>Skyreach's wind<br/>(Busy; Nimble still walks)"] --> D[Taunted] --> E[Silenced] --> F["Empty slot"] --> G["Rooted<br/>(movement spells only)"] --> R(["Recast open:<br/>nothing else blocks"]) --> H["Not learned<br/>(rank 0)"] --> I[Passive] --> J["On cooldown"] --> K["Not enough mana<br/>(Fervor heroes: burned out,<br/>read as Silenced, instead)"]
```

Stun, root, slow, taunt, silence, hex, fear and blind (and Chill) all go through `CrowdControl.Duration` when applied: an **Unstoppable** unit gets none of them (0 s), and Wren's Still Mind shortens them for allies near him.

## TryCast

```mermaid
flowchart TD
    A["TryCast(slot, point, target)"] --> B{"GetCastBlock = None?"}
    B -- no --> X(["false"])
    B -- yes --> RC{"Recast window open?<br/>(Return's: only with no charge left)"}
    RC -- yes --> RC1(["Run the second part (no mana);<br/>close the window, start the cooldown"])
    RC -- no --> C["Normalise the order:<br/>Instant → own position, no target<br/>Unit → target must be valid; aim at it<br/>Point → no target"]
    C --> D{"In cast range?"}
    D -- no --> X
    D -- yes --> E["BuildModifiers: hero-wide bonuses,<br/>ultimate multipliers (R),<br/>damage type, then each active mod"]
    E --> F["Pay mana:<br/>cost(rank) × timed multiplier × (1 + mods' mana bonus)<br/>(Fervor heroes pay nothing here)"]
    F --> G["Cooldown = base(rank) × cooldownMultiplier<br/>× ultimate multiplier (R)<br/>× max(0.1, 1 + mods' cooldown bonus)"]
    G --> H{"Spell has charges?<br/>(its own, or Twin's 2)"}
    H -- yes --> H1["Spend a charge;<br/>it recharges in the background"]
    H -- no --> H2["Start the cooldown<br/>(× timed multiplier, e.g. Spell Storm)"]
    H1 --> I
    H2 --> I["Face the target point"]
    I --> J["Break stealth · expose in brush"]
    J --> K["ability.Execute(context)<br/>projectile, area, buff... (see damage.md for hits)"]
    K --> KF["Fervor heroes (Varga):<br/>Fervor + half the cost (may burn out)"]
    KF --> L["Casted event"]
    L --> M["After-cast mods:<br/>Momentum (move speed), Evasive (damage reduction)"]
    M --> N{"Echo mod?"}
    N -- yes --> N1(["After the delay, cast again at the same spot,<br/>weaker, if the caster is alive and not stunned"])
    N -- no --> Z(["true"])
```

**Recasts** (Storm Hammer, Frostcut, Shatterpoint, Long Draw's release, and any dash with the Return mod): a spell's first part can call `AbilityCaster.OpenRecast(slot, seconds, second part)`. While the window is open the slot's targeting is Instant, the cooldown that just started is held back, and the next cast runs the second part. When the window closes (used or timed out) the held cooldown starts. On the game server the open window is a bit in `NetworkHero`'s hero bits, so the client's HUD and input see it.

Cooldowns also subtract a talent hook named by `AbilityDefinition.cooldownHook` (Calla's Purifying Bloom: 2 s shorter), down to 0.5 s.

Ranks: basic spells go up to rank 5 (rank r needs level 2r − 1); the ultimate up to rank 3 (rank r needs level 6 + 5(r − 1)).

## On the game server

The client doesn't run the spell. It sends the order; the server checks and casts it; the results come back as synced numbers and visual messages.

```mermaid
sequenceDiagram
    participant C as Player's client
    participant S as Game server
    participant O as Other clients

    C->>C: BeginCast: GetCastBlock (on the synced copy)
    C->>S: CastServerRpc(slot, point, target)
    S->>S: slot valid? resolve the target
    S->>S: OrderCast: GetCastBlock, walk into range, TryCast
    S->>S: Execute: spell effects, damage
    S-->>C: NetworkVariables: mana, cooldown end times, charges
    S-->>C: ClientRpcs: spell looks, projectiles, damage numbers
    S-->>O: the same ClientRpcs
    Note over C,O: Health arrives through NetworkUnit.<br/>Clients never deal damage themselves.
```

There is no client-side prediction yet: the cast shows up after a round trip to the server. A proposal is in `moba-arpg-ideas`, `game-performance/spell-prediction`.
