# Match flow

How a player gets from the menu into a match on the game server and back, and how the match is recorded on their account.

**Source files:** `Assets/_Project/Scripts/Net/GameClient.cs`, `Net/GameServer.cs`, `Net/GameServer.Lobby.cs`, `Net/NetLobby.cs`, `Net/NetSession.cs`, `Match/MatchBootstrap.cs`, `Match/MatchSettings.cs`, `Online/MatchService.cs`, `Online/MatchReporter.cs`, `Online/PostMatch.cs`, `GameManager.cs`

## The game server's phases

One game server process runs one match, then quits; Docker restarts it for the next one.

```mermaid
stateDiagram-v2
    [*] --> Queue: server starts<br/>(map: setting or random)
    Queue --> Queue: last player leaves<br/>(fresh random map)
    Queue --> Lobby: 15 s after the first player,<br/>or 6 players (full)
    Lobby --> Loading: 60 s pick time ends,<br/>5 s after everyone locked in,<br/>or a player presses Start now
    Loading --> Match: map loaded, heroes spawned
    Match --> [*]: a core falls<br/>→ record the match, quit 15 s later
```

| Phase | Who can connect |
|---|---|
| Queue, Lobby | Anyone, up to 6 players (3 per team) |
| Loading | Nobody ("the match is starting") |
| Match | Only a logged-in player who left this match, to take back their hero |

## From the menu to the match

```mermaid
sequenceDiagram
    actor P as Player
    participant C as Game client
    participant B as Backend
    participant S as Game server

    P->>C: Find match
    opt Logged in
        C->>B: POST /me/join-ticket
        B-->>C: short-lived ticket
    end
    C->>S: connect (name + ticket)
    S->>B: POST /server/join-tickets/redeem (server key)
    B-->>S: account id
    S-->>C: approved (or a reason: full, starting, running)

    Note over S: Queue: wait for more players
    S-->>C: lobby state (JSON message, on every change and once a second)
    Note over S: Lobby: players dealt onto both teams in join order,<br/>bots take free seats and pick a moment apart
    C->>S: pick a hero (no duplicates within a team)
    Note over S: Pick time over: random heroes for anyone still picking

    S->>C: load the map scene
    S->>S: spawn bots, then each player's hero (owned by that player)
    Note over C,S: The match runs on the server.<br/>See spell-cast.md and damage.md.

    Note over S: A core dies → GameManager.MatchEnded
    S->>B: POST /server/matches (snapshot, each player's account)
    S-->>C: winner
    P->>C: Continue
    C->>C: back to the menu, on the match analysis
    Note over S: 15 s later the server quits, and Docker restarts it
```

The server records the match only if it has a backend key and at least one logged-in player was in it.

## Leaving and rejoining

```mermaid
flowchart TD
    L["Player disconnects"] --> Q{"Phase?"}
    Q -- "Queue / Lobby" --> Q1(["Their seat goes to a bot,<br/>keeping a locked-in pick"])
    Q -- Match --> M["Their hero stays in the match,<br/>now owned by the server"]
    M --> R["They connect again with a join ticket"]
    R --> R1{"Their account has<br/>a hero left in this match?"}
    R1 -- no --> RX(["Refused: a match is running"])
    R1 -- yes --> R2(["Approved: once the map has synced,<br/>the hero is handed back to them"])
```

## Offline matches (practice against bots)

When the player is logged in, `MatchReporter` registers the match when it starts (`POST /matches`) and sends the result when a core falls (`POST /matches/{id}/result`). A match left early stays unfinished on the account. Matches where the cheat menu was used are marked and kept out of the player's stats.
