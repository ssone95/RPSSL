# Game Rules Reference — RPSSL

> **Navigation**: [Index](INDEX.md) · [Gameplay Plan](GAMEPLAY_PLAN.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [Database](DATABASE.md)

> 📊 **Interactive Move Matrix**: [docs/diagrams/move-matrix.html](diagrams/move-matrix.html)

This document is the canonical rules reference for moves, pairwise outcomes, scoring, game modes, and game-result semantics. Lifecycle behavior such as join links, leave, refresh, and reconnect lives in [Gameplay Plan](GAMEPLAY_PLAN.md).

---

## 1. Moves

| Move | API wire value | DB `smallint` | Beats |
|------|----------------|---------------|-------|
| Rock | `"Rock"` | `1` | Scissors, Lizard |
| Paper | `"Paper"` | `2` | Rock, Spock |
| Scissors | `"Scissors"` | `3` | Paper, Lizard |
| Lizard | `"Lizard"` | `4` | Paper, Spock |
| Spock | `"Spock"` | `5` | Rock, Scissors |

Internal enum values are not valid request-body moves:

| Internal value | DB `smallint` | Storage behavior |
|----------------|---------------|------------------|
| `Forfeit` | `-1` | Reserved internal value; not sent by clients |
| `None` | `0` | Reserved internal value; missing moves are stored as `NULL` in `round_moves.move` |

---

## 2. Win Matrix

Read row = attacker, column = defender. ✅ = row move wins. ❌ = row move loses. — = draw.

| | Rock | Paper | Scissors | Lizard | Spock |
|---|------|-------|----------|--------|-------|
| **Rock** | — | ❌ | ✅ Crushes | ✅ Crushes | ❌ |
| **Paper** | ✅ Covers | — | ❌ | ❌ | ✅ Disproves |
| **Scissors** | ❌ | ✅ Cuts | — | ✅ Decapitates | ❌ |
| **Lizard** | ❌ | ✅ Eats | ❌ | — | ✅ Poisons |
| **Spock** | ✅ Vaporizes | ❌ | ✅ Smashes | ❌ | — |

### Flavor text

| Winner | Loser | Text |
|--------|-------|------|
| Rock | Scissors | Rock crushes Scissors |
| Rock | Lizard | Rock crushes Lizard |
| Paper | Rock | Paper covers Rock |
| Paper | Spock | Paper disproves Spock |
| Scissors | Paper | Scissors cuts Paper |
| Scissors | Lizard | Scissors decapitates Lizard |
| Lizard | Paper | Lizard eats Paper |
| Lizard | Spock | Lizard poisons Spock |
| Spock | Rock | Spock vaporizes Rock |
| Spock | Scissors | Spock smashes Scissors |

---

## 3. Scoring

### 3.1 Pairwise round points

Every submitted move is evaluated against each opponent's submitted move.

| Pairwise result | Points |
|-----------------|--------|
| Win | `+2` |
| Draw | `+1` |
| Loss | `+0` |
| No move / timeout / explicit leave before resolution | `+0` |

In two-player modes, a round produces the familiar `2 / 1 / 0` result. In multiplayer, a player can score against multiple opponents in the same round; for example, beating two opponents in a three-player round yields `4` round points.

### 3.2 Round result labels

| Label | Meaning |
|-------|---------|
| `Win` | The player has at least one winning pairwise result in the round |
| `Draw` | The player has no wins and at least one draw |
| `Loss` | The player has no wins or draws, or no move was recorded |

Round labels are stored on `round_moves.round_result`; cumulative round points are stored on the participant and emitted in `RoundResolved`.

### 3.3 Match result

After the final round, each participant's round points are summed.

| Condition | Match result |
|-----------|--------------|
| Unique highest total score | `Win` for that participant; `Loss` for the others |
| Two or more participants tie for highest score | `Draw` for tied top participants; `Loss` for the others |

### 3.4 Leaderboard points

Leaderboard `total_points` is a match-result score, not a sum of round points.

| Match result | Leaderboard point delta |
|--------------|-------------------------|
| `Win` | `+3` |
| `Draw` | `+1` |
| `Loss` | `+0` |
| Default loss on abort | `+0` |

Leaderboard ranking orders by `total_points DESC`, then `total_wins DESC`.

---

## 4. Game Modes

| Mode | API value | Participants | Lobby | Auto-start | COMPUTER |
|------|-----------|--------------|-------|------------|----------|
| PVE | `"Pve"` | 2: human + COMPUTER | No | Immediately | Yes |
| PVP | `"Pvp"` | 2 humans | Yes | When seat 2 fills | No |
| Multiplayer | `"PvpMultiplayer"` | 3–9 humans | Yes | When `expectedPlayers` fills | No |

### PVE

The COMPUTER player occupies seat 2. Its move is selected at round resolution time. COMPUTER rows do not receive human stats or leaderboard updates.

### PVP

The lobby creator receives a `joinToken` and frontend `joinUrl`. Browser share links use `/play/join/{joinToken}`; the UI route calls `POST /v2/Games/join/{joinToken}` after authentication. Filling the second seat starts the game.

### Multiplayer

The creator chooses `expectedPlayers` from 3 to 9. The lobby broadcasts `LobbyState` while pending and starts automatically when the expected count is reached.

---

## 5. Leave, Refresh, Reconnect, and Rejoin

| Scenario | Game effect | Active-game gate |
|----------|-------------|------------------|
| Browser refresh | Game preserved | Still bound to same game |
| SignalR reconnect | Game preserved; client calls `JoinGameGroup(gameGuid)` | Still bound to same game |
| HTTP state recovery | `GET /v2/Games/{gameGuid}/state` returns snapshot only | Still bound to same game |
| Confirmed explicit leave | `left_at` and disconnected presence are recorded | Still bound to same game |
| Existing participant returns | `JoinGameGroup(gameGuid)` restores presence for non-terminal games | Still bound to same game |

Explicit leave never releases the player to start or join another game. Only `Completed` or `Aborted` terminal status releases the one-active-game rule.

---

## 6. Timers and Missing Moves

| Timer | Default | Expiry behavior |
|-------|---------|-----------------|
| Lobby timeout | 120 seconds | Pending lobby aborts with `LobbyTimeout` |
| Round timeout | 10 seconds | Missing moves are recorded as no-move losses |
| Sweeper interval | 1 second | Server checks expired lobbies and rounds |

Missing moves store:

| Column | Value |
|--------|-------|
| `round_moves.move` | `NULL` |
| `round_moves.points_earned` | `0` |
| `round_moves.round_result` | `Loss` |
| `round_moves.submitted_at` | `NULL` |

---

## 7. Abort Reasons

| Abort reason | Trigger | Stats impact |
|--------------|---------|--------------|
| `LobbyTimeout` | Lobby not filled before deadline | Existing human participants receive a default loss |
| `MassDisconnect` | More than half of in-scope participants disconnected at round start | Human participants in scope receive a default loss |
| `Admin` | Admin action | No automatic stats impact unless the action defines one |
| `HostLeft` | Reserved enum value | Explicit leave does not currently use it |
| `PlayerAbandoned` | Reserved/default-loss abort reason | Default loss if an abort path uses it |

Default loss writes `Loss` to stats and leaderboard, increments `games_played`, and adds `0` leaderboard points.

---

## 8. One Active Game Rule

A player may not start or join a different game while they are a participant in any `Pending` or `Active` game, even if `left_at` is set. Attempts return `409 Conflict` with `active_game_exists`. `GET /v2/Users/me` exposes `activeGame` so the UI can show Resume.
