# Game logic diagrams

Diagrams of how the game's systems work, drawn from the code as it is on `dev`. GitHub draws the [Mermaid](https://mermaid.js.org/) blocks as diagrams; in an editor they are plain text.

| Diagram | What it shows |
|---|---|
| [Damage](damage.md) | Damage types and matchups, every step from a hit to lost health, type effects, deaths and bounties |
| [Casting a spell](spell-cast.md) | Input and targeting, what blocks a cast, mana and cooldowns, casting on the game server |
| [Shop spells](spells.md) | The 40 shop spells: what each spell type does from cast to hit, and every spell's numbers and names per damage type |
| [Mods](mods.md) | Sockets, when a mod is active, how mods add up, where each acts in a cast, the 60 mods' numbers, and which spells each fits |
| [Map objectives](objectives.md) | Spawn timers, Essence Shards, Shrines, Juggernaut, Reliquary, Guardian and their rewards, Skyreach's wind currents, Frontier's outposts, Gloamwood's night, Ironpass's War Cart, Clockwork's gates |
| [Match flow](match-flow.md) | Queue, champion select, the match and its recording on the backend, leaving and rejoining |

### Heroes

One page per hero: stats, resistances and base type, the signature spell and the three ultimates, a flowchart of the passive, and the ascension tree.

| Hero | Role and passive |
|---|---|
| [Kael](heroes/kael.md) | Ranger · Hunter's Mark |
| [Vesh](heroes/vesh.md) | Chronomancer · Echo |
| [Brann](heroes/brann.md) | Artificer · Masterwork Gear |
| [Torvald](heroes/torvald.md) | Bulwark · Bulwark |
| [Nyx](heroes/nyx.md) | Stalker · Ambush |
| [Thessa](heroes/thessa.md) | Windrunner · Tailwind |
| [Oren](heroes/oren.md) | Ember Duelist · Kindled Blade |
| [Ilsa](heroes/ilsa.md) | Frostwarden · Permafrost |
| [Maela](heroes/maela.md) | Grovekeeper · Verdant Bond |
| [Corvin](heroes/corvin.md) | Stormcaller · Static Charge |
| [Dagna](heroes/dagna.md) | Ironclad · Iron Will |
| [Halvard](heroes/halvard.md) | Stormhammer · Live Wire |
| [Eira](heroes/eira.md) | Frostblade · Cold Steel |
| [Calla](heroes/calla.md) | Bloomcaller · Renewal |
| [Mirela](heroes/mirela.md) | Rimeshaper · Cold Front |
| [Ottar](heroes/ottar.md) | Snarewright · Snare Mastery |
| [Wren](heroes/wren.md) | Wind Sage · Still Mind |
| [Sable](heroes/sable.md) | Skyhunter · Steady Aim |
| [Varga](heroes/varga.md) | Pyromancer · Burnout |
| [Fen](heroes/fen.md) | Wildheart · Wild Shape |

## Keeping them up to date

- A PR that changes the logic a diagram shows updates that diagram in the same PR. Each file lists the source files it covers under **Source files**.
- Numbers (timers, percentages, bonuses) are written as they are in the code. When a number changes, change it here too.
- A new system gets its own file here, with a line in the table above.
- Keep them readable: show the steps and decisions that matter for how the game plays, not every line of code.

To preview a diagram before pushing, paste the block into the [Mermaid live editor](https://mermaid.live/), or open the file on GitHub.
