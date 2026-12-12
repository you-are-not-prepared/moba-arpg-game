# Game logic diagrams

Diagrams of how the game's systems work, drawn from the code as it is on `dev`. GitHub draws the [Mermaid](https://mermaid.js.org/) blocks as diagrams; in an editor they are plain text.

| Diagram | What it shows |
|---|---|
| [Damage](damage.md) | Damage types and matchups, every step from a hit to lost health, type effects, deaths and bounties |
| [Casting a spell](spell-cast.md) | Input and targeting, what blocks a cast, mana and cooldowns, casting on the game server |
| [Map objectives](objectives.md) | Spawn timers, Essence Shards, Shrines, Juggernaut, Reliquary, Guardian and their rewards |
| [Match flow](match-flow.md) | Queue, champion select, the match and its recording on the backend, leaving and rejoining |

## Keeping them up to date

- A PR that changes the logic a diagram shows updates that diagram in the same PR. Each file lists the source files it covers under **Source files**.
- Numbers (timers, percentages, bonuses) are written as they are in the code. When a number changes, change it here too.
- A new system gets its own file here, with a line in the table above.
- Keep them readable: show the steps and decisions that matter for how the game plays, not every line of code.

To preview a diagram before pushing, paste the block into the [Mermaid live editor](https://mermaid.live/), or open the file on GitHub.
