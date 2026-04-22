# Gameplay Plan: RPSLS

> **Navigation**: [Index](INDEX.md) · [Game Rules](GAME_RULES.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [UI Plan](UI_PLAN.md) · [Backend Plan](BACKEND_PLAN.md)

This document is the behavioral source of truth for the v2 game lifecycle. It describes how players enter, join, leave, refresh, reconnect, and complete PVE, PVP, and multiplayer games. Detailed endpoint schemas live in the [API Reference](api/API_REFERENCE.md); hub payloads live in the [SignalR Guide](api/SIGNALR_GUIDE.md); move rules and scoring constants live in [Game Rules](GAME_RULES.md).

---

## 1. Audience and Canonical Sources

| Audience | Use this document for | Canonical detail elsewhere |
|----------|-----------------------|----------------------------|
| Product and QA | End-to-end gameplay flows and edge cases | [Game Rules](GAME_RULES.md) for move outcomes |
| Frontend developers | Route behavior, refresh/reconnect semantics, lobby room expectations | [UI Plan](UI_PLAN.md) and [SignalR Guide](api/SIGNALR_GUIDE.md) |
| Backend developers | Lifecycle invariants, one-active-game behavior, timer semantics | [Backend Plan](BACKEND_PLAN.md), [Database](DATABASE.md), and [API Reference](api/API_REFERENCE.md) |

---

## 2. Lifecycle Contract Summary

| Contract | Current behavior |
|----------|------------------|
| Browser invite link | The shareable frontend route is `/play/join/{joinToken}`. That route authenticates the user, then calls `POST /v2/Games/join/{joinToken}`. |
| Room route | `/play/room/{gameGuid}` is the single room route for both pending lobbies and active games. |
| API join endpoint | New participants join pending lobbies with `POST /v2/Games/join/{joinToken}`. The request body is empty. |
| Active-game gate | A player with any `Pending` or `Active` participant row is blocked from starting or joining a different game. |
| Resume source | `GET /v2/Users/me` returns `activeGame` when the player has a non-terminal game; the UI should offer Resume instead of another start/join action. |
| Refresh/reconnect | Browser refresh, route reload, and automatic SignalR reconnect preserve the game. They must not call the HTTP leave endpoint. |
| SignalR group rejoin | After connect or reconnect, the room calls `JoinGameGroup(gameGuid)` to resubscribe and receive a fresh `GameStateDto`. |
| HTTP recovery | `GET /v2/Games/{gameGuid}/state` is a snapshot fallback and rehydration endpoint; it does not subscribe to the SignalR group. |
| Explicit leave | Only confirmed in-app Leave or confirmed in-app navigation calls `POST /v2/Games/{gameGuid}/leave`. It stamps presence (`left_at`, disconnected state) but does not complete/abort the game and does not release the active-game gate. |
| Rejoin by participant | Existing participants may return to the same non-terminal game through `/play/room/{gameGuid}` and `JoinGameGroup(gameGuid)`, which restores presence. They do not use the invite join endpoint to create a second participant row. |
| Pending-lobby event | `LobbyState` is the realtime event for pending lobby roster/deadline changes. |
| Scoreboard visibility | Completed games become eligible for the mode scoreboard. The [API Reference](api/API_REFERENCE.md#leaderboard) owns the response contract; [Database](DATABASE.md#scoreboard-read-model) owns reset cutoff semantics. |

---

## 3. Player Lifecycle and Gating

### 3.1 Authenticated entry

1. The user authenticates with Keycloak and the UI obtains a JWT.
2. On app load, the UI calls `GET /v2/Users/me`.
3. The API syncs the user once per request, resolves or creates the user record, and returns profile state.
4. The response includes `activeGame` when the player is already in a `Pending` or `Active` game.

The v1 quickplay endpoints remain anonymous, stateless, and frozen. New gameplay work targets v2 only.

### 3.2 Status flags

| Flag | UI behavior | Enforcement |
|------|-------------|-------------|
| `user.isBanned` | Show lock-out screen | Every authenticated endpoint rejects gameplay |
| `player.isSuspended` | Disable play controls with reason/countdown | Gameplay endpoints reject start, join, move, and admin-protected operations as appropriate |
| `player` missing | Create profile before gameplay | Start/join requires a playable player profile |
| `activeGame` present | Show Resume link to `/play/room/{gameGuid}` | Start/join of a different game returns `409 active_game_exists` |

### 3.3 One active game

A player is bound to one non-terminal game at a time. The rule applies to both `Pending` lobbies and `Active` games, even after explicit leave has stamped `left_at`. The only allowed action is to resume/rejoin that same game until it reaches `Completed` or `Aborted`.

---

## 4. Modes

| Mode | Start endpoint | Participants | Lobby | Start condition |
|------|----------------|--------------|-------|-----------------|
| PVE | `POST /v2/Games/pve` | Human + COMPUTER | No | Starts immediately |
| PVP | `POST /v2/Games/pvp` | 2 humans | Yes | Second participant joins |
| Multiplayer | `POST /v2/Games/multiplayer` | 3–9 humans | Yes | `expectedPlayers` count is reached |

### 4.1 PVE

PVE creates an `Active` game immediately with the human in seat 1 and COMPUTER in seat 2. Round 1 starts immediately. The COMPUTER move is selected at round resolution time through the random-choice provider and is never a lobby participant.

### 4.2 PVP

PVP creates a `Pending` game with seat 1 occupied by the initiator, a `joinToken`, a frontend `joinUrl`, and a lobby deadline. The initiator shares `/play/join/{joinToken}`. When another authenticated player opens that route, the UI calls `POST /v2/Games/join/{joinToken}`. Filling seat 2 clears the join token/deadline, marks the game `Active`, broadcasts `GameStarted`, and starts round 1.

### 4.3 Multiplayer

Multiplayer is the same lobby contract as PVP, except the creator supplies `expectedPlayers` from 3 to 9. The lobby remains `Pending` until exactly that count is reached or the lobby deadline expires. Every successful join before the final seat broadcasts `LobbyState`; the final join transitions the game to `Active`.

---

## 5. Game and Round Model

### 5.1 Game states

```mermaid
stateDiagram-v2
    [*] --> Pending: PVP / multiplayer create
    [*] --> Active: PVE create
    Pending --> Active: lobby filled
    Pending --> Aborted: lobby timeout or admin
    Active --> Completed: final round resolved
    Active --> Aborted: mass disconnect or admin
```

### 5.2 Round states

```mermaid
stateDiagram-v2
    [*] --> WaitingForMoves
    WaitingForMoves --> Resolving: all required moves or deadline
    Resolving --> Resolved
```

Round outcomes, pairwise multiplayer scoring, match results, and leaderboard point deltas are defined in [Game Rules](GAME_RULES.md#3-scoring).

---

## 6. Timers, Forfeits, and Completion

| Timer | Default | Source of truth | Expiry effect |
|-------|---------|-----------------|---------------|
| Lobby deadline | 120 seconds | Server clock on `games.lobby_deadline` | Pending game aborts with `LobbyTimeout` |
| Round deadline | 10 seconds | Server clock on `rounds.deadline_at` | Missing moves are recorded as no-move losses |
| Sweeper interval | 1 second | Server hosted service | Picks up expired lobbies and rounds |

The UI may show countdowns, but the server owns all deadline decisions. A missing move writes `round_moves.move = NULL`, `points_earned = 0`, and `round_result = Loss`. When the final configured round resolves, the API marks the game `Completed`, writes participant match results, updates player stats and leaderboard rows, makes the completed game eligible for the mode scoreboard, and broadcasts `GameCompleted`.

---

## 7. Leave, Refresh, Reconnect, and Rejoin

### 7.1 Refresh and automatic reconnect

Refresh and reconnect are preservation paths:

1. Recreate or restart the SignalR connection with automatic reconnect enabled.
2. Call `JoinGameGroup(gameGuid)` after the connection is live or reconnected.
3. Rehydrate from the returned `GameStateDto`.
4. If SignalR cannot be restored but HTTP works, call `GET /v2/Games/{gameGuid}/state` as a read-only fallback.

Do not call `POST /v2/Games/{gameGuid}/leave` during refresh, tab reload, network loss, or automatic reconnect.

### 7.2 Explicit leave

Explicit leave is a user-confirmed gameplay action. It is used when the player clicks Leave or confirms in-app navigation away from the room. The API stamps `game_participants.left_at`, marks the participant disconnected, and broadcasts the relevant presence/lobby update, but the game remains non-terminal.

Explicit leave does not release the one-active-game rule. The player cannot start or join another game until this one completes or aborts.

### 7.3 Rejoin by existing participant

An existing participant may rejoin the same `Pending` or `Active` game by returning to `/play/room/{gameGuid}` and calling `JoinGameGroup(gameGuid)`. The hub validates that the caller is already a participant, rejects terminal games, restores presence, and returns `GameStateDto`.

First-time joiners use `/play/join/{joinToken}` and `POST /v2/Games/join/{joinToken}`. Existing participants do not use that endpoint for resume.

---

## 8. Realtime Synchronization

SignalR runs at `/hubs/game`. The [SignalR Guide](api/SIGNALR_GUIDE.md) owns method signatures, payload shapes, and examples.

### 8.1 Client to server

| Method | Purpose |
|--------|---------|
| `JoinGameGroup(gameGuid)` | Subscribe/resubscribe an existing participant and receive `GameStateDto` |
| `LeaveGameGroup(gameGuid)` | Unsubscribe from realtime events without changing game state |

### 8.2 Server to client

| Event | When it fires |
|-------|---------------|
| `LobbyState` | Pending lobby roster/deadline changes |
| `GameStarted` | Lobby fills and transitions to active |
| `RoundStarted` | New round deadline begins |
| `MoveAcknowledged` | Caller-only confirmation after a move is stored |
| `RoundResolved` | Round moves and scores are revealed |
| `ParticipantConnectionChanged` | Participant connection or restored presence changes |
| `GameCompleted` | Final round resolves |
| `GameAborted` | Pending/active game aborts |

Moves are submitted over HTTP with `POST /v2/Games/{gameGuid}/rounds/{roundNumber}/move`; realtime events keep every room synchronized.

---

## 9. Abort and Default-Loss Semantics

| Abort reason | Trigger | Stats impact |
|--------------|---------|--------------|
| `LobbyTimeout` | Lobby remains pending past its deadline | Existing human participants receive a default loss |
| `MassDisconnect` | More than half of non-left participants are disconnected at round start | Human participants in scope receive a default loss |
| `Admin` | Admin abort path | No automatic stats impact unless the admin action defines one |
| `HostLeft` | Reserved enum value; explicit leave does not currently abort the lobby | None from explicit leave |
| `PlayerAbandoned` | Reserved/default-loss abort reason; explicit leave currently marks presence only | Default loss if an abort path uses it |

Default loss means `player_stats` and `leaderboard` both record a loss, `games_played += 1`, and leaderboard points do not increase.

---

## 10. Happy Paths

### 10.1 PVP invite

1. Alice calls `POST /v2/Games/pvp`.
2. API returns `LobbyDto` with `gameGuid`, `joinToken`, `joinUrl`, and `lobbyDeadline`.
3. Alice enters `/play/room/{gameGuid}` and calls `JoinGameGroup(gameGuid)`.
4. Alice shares `/play/join/{joinToken}`.
5. Bob opens the link, authenticates, and the UI calls `POST /v2/Games/join/{joinToken}`.
6. The game starts when Bob fills the final seat; both clients receive/recover `GameStarted` and round state.

### 10.2 Refresh in an active room

1. Browser reloads `/play/room/{gameGuid}`.
2. UI loads auth and current user state.
3. UI connects SignalR and calls `JoinGameGroup(gameGuid)`.
4. The returned `GameStateDto` restores the room; no leave call is made.

### 10.3 Confirmed in-app leave and resume

1. Player confirms Leave in the room.
2. UI calls `POST /v2/Games/{gameGuid}/leave`.
3. API stamps `left_at` and the active-game gate remains in force.
4. `GET /v2/Users/me` still returns `activeGame`.
5. Player resumes the same game through `/play/room/{gameGuid}`; `JoinGameGroup` restores presence if the game is non-terminal.

---

## 11. Resolved Decisions

| Decision | Outcome |
|----------|---------|
| Lobby join links | Frontend share route `/play/join/{joinToken}`; API join route `POST /v2/Games/join/{joinToken}` |
| Room model | One `/play/room/{gameGuid}` page handles pending and active state |
| Reconnect | Always call `JoinGameGroup(gameGuid)` after reconnect; HTTP state is fallback only |
| Explicit leave | Presence change only; it does not complete/abort the game and does not release one-active-game |
| Existing participant rejoin | Allowed for non-terminal games through the room route and hub group join |
| Pending lobby event | `LobbyState` |
| Move secrecy | Blind submit; moves reveal together on `RoundResolved` |
| Move resubmission | First submission wins; duplicate submits conflict |

---

## 12. Out of Scope

- Spectator mode
- Rematch flow
- Tournament brackets
- Friend lists and persistent invites
- Chat
- Mobile push notifications
