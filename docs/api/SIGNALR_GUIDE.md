# SignalR Integration Guide — RPSSL

> **Navigation**: [Index](../INDEX.md) · [API Reference](API_REFERENCE.md) · [Game Rules](../GAME_RULES.md) · [Architecture](../ARCHITECTURE.md)

> 📊 **Interactive Sequence Diagrams**: [docs/diagrams/signalr-flow.html](../diagrams/signalr-flow.html)

---

## 1. Connection

### Hub URL

```text
wss://localhost:5001/hubs/game
```

(Or `ws://localhost:5000/hubs/game` for plain HTTP in development.)

### Authentication

SignalR does not forward the `Authorization` header automatically in all clients. Pass the JWT as a query parameter:

```text
wss://localhost:5001/hubs/game?access_token=<jwt>
```

The ASP.NET Core SignalR middleware reads `access_token` from the query string for WebSocket connections.

**Required role**: `rpsls-user`. Connections without a valid token or without the user role are rejected with `401`.

### JavaScript client example

```javascript
import * as signalR from "@microsoft/signalr";

const token = await getKeycloakToken(); // your auth helper

const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://localhost:5001/hubs/game", {
    accessTokenFactory: () => token
  })
  .withAutomaticReconnect()
  .build();

await connection.start();
```

### Connection lifecycle

On `OnConnectedAsync` the hub:
1. Calls `IUserSyncService.SyncCurrentUserAsync` — provisions the user if new.
2. Calls `IPlayerRepository.GetByUserIdAsync` — resolves the player.
3. Stores `UserId` and `PlayerId` in `Context.Items` — hub methods read from here without re-querying.

Subsequent hub calls within the same connection make no additional DB sync calls.

---

## 2. Client → Server Methods

Methods are invoked by the client on the connection object.

### `JoinGameGroup(gameGuid)`

Subscribe or resubscribe to all real-time events for a game. Must be called before any events will be received. Returns a full game snapshot.

```typescript
const snapshot = await connection.invoke("JoinGameGroup", gameGuid);
```

| Parameter | Type | Description |
|-----------|------|-------------|
| `gameGuid` | `string` (UUID) | The game to subscribe to. |

**Returns**: `GameStateDto` (same shape as `GET /v2/Games/{guid}/state` response).

```json
{
  "gameGuid": "018e...",
  "mode": "Pvp",
  "status": "Active",
  "totalRounds": 5,
  "expectedPlayers": 2,
  "joinToken": null,
  "joinUrl": null,
  "lobbyDeadlineUtc": null,
  "currentRound": {
    "roundNumber": 2,
    "deadlineAt": "2026-04-24T12:00:10Z"
  },
  "participants": [
    {
      "playerGuid": "018e...",
      "displayName": "Alice",
      "totalScore": 2,
      "roundsWon": 1,
      "roundsLost": 0,
      "roundsDrawn": 1,
      "matchResult": "Pending",
      "isConnected": true
    }
  ]
}
```

`currentRound` is `null` when status is `Pending` or `Completed`. `joinToken`/`joinUrl` are populated only for `Pending` lobbies; they are `null` for PVE and for games that have already started. For a lobby-state snapshot (`Pending`), `lobbyDeadlineUtc` is set. For browser sharing, derive `${window.location.origin}/play/join/{joinToken}` from `joinToken`; do not copy an API `joinUrl`.

`JoinGameGroup` only attaches an existing participant to the SignalR group. It never creates a brand-new participant; first-time lobby joins must use `POST /v2/Games/join/{joinToken}` via the frontend `/play/join/{joinToken}` route. If an existing participant previously left a non-terminal game, rejoining restores presence and connection state.

**Errors**: Throws `HubException` if the player is not a participant, the game is terminal, or the game is not found.

---

### `LeaveGameGroup(gameGuid)`

Unsubscribe from game events. Does **not** affect game state — the player remains a participant. Browser refresh/remount cleanup should call this method only. For explicit leave or confirmed in-app navigation away, call `POST /v2/Games/{gameGuid}/leave` and then `LeaveGameGroup`.

```typescript
await connection.invoke("LeaveGameGroup", gameGuid);
```

---

## 3. Server → Client Events

Register handlers before calling `JoinGameGroup(gameGuid)`. Raw SignalR clients may register before `connection.start()`; the RPSSL UI registers after `connect()` but before the join call so no group events are missed during the join round trip.

### `LobbyState`

Fires while a lobby is still `Pending` whenever the participant list changes.

```typescript
connection.on("LobbyState", (data: { participants: ParticipantView[]; expectedPlayers: number; lobbyDeadline: string | null }) => { ... });
```

**Payload:**
```json
{
  "participants": [
    {
      "playerGuid": "018e...",
      "displayName": "Alice",
      "seat": 1,
      "isConnected": true,
      "totalScore": 0,
      "roundsWon": 0,
      "roundsLost": 0,
      "roundsDrawn": 0,
      "matchResult": "Pending"
    }
  ],
  "expectedPlayers": 4,
  "lobbyDeadline": "2026-04-24T12:02:00Z"
}
```

---

### `GameStarted`

Fires when a lobby fills to its `expectedPlayers` count and transitions to `Active`.

```typescript
connection.on("GameStarted", (data: GameStartedDto) => { ... });
```

**Payload**: Slim `GameStartedDto` — not the full `GameStateDto`.

```json
{
  "gameGuid": "018e...",
  "mode": "Pvp",
  "totalRounds": 5,
  "participants": [
    {
      "playerGuid": "018e...",
      "displayName": "Alice",
      "seat": 0,
      "isConnected": true,
      "totalScore": 0,
      "roundsWon": 0,
      "roundsLost": 0,
      "roundsDrawn": 0,
      "matchResult": "Pending"
    }
  ],
  "firstRound": {
    "roundNumber": 1,
    "deadlineAt": "2026-04-24T12:00:10Z",
    "connectedPlayerGuids": ["018e..."]
  }
}
```

---

### `RoundStarted`

Fires when a new round is created and the move timer begins.

```typescript
connection.on("RoundStarted", (data: { roundNumber: number; deadlineAt: string; connectedPlayerGuids: string[] }) => { ... });
```

**Payload:**
```json
{
  "roundNumber": 2,
  "deadlineAt": "2026-04-24T12:00:10Z",
  "connectedPlayerGuids": ["018e...", "018e..."]
}
```

The client should start a local countdown to `deadlineAt`. The server also enforces the deadline independently. `connectedPlayerGuids` lists which participants were online when the round started.

---

### `RoundResolved`

Fires after all moves are processed (all participants submitted, or timer expired). Reveals all moves simultaneously.

```typescript
connection.on("RoundResolved", (result: RoundResultDto) => { ... });
```

**Payload:**
```json
{
  "roundNumber": 2,
  "isDraw": false,
  "moves": [
    { "playerGuid": "018e...", "displayName": "Alice", "move": "Rock", "roundResult": "Win", "pointsEarned": 2 },
    { "playerGuid": "018e...", "displayName": "Bob",   "move": "Scissors", "roundResult": "Loss", "pointsEarned": 0 }
  ],
  "scores": [
    { "playerGuid": "018e...", "cumulativeScore": 4 },
    { "playerGuid": "018e...", "cumulativeScore": 0 }
  ],
  "resolvedAtUtc": "2026-04-24T12:00:08Z"
}
```

**Move secrecy**: Opponent moves are **not** revealed before `RoundResolved`. `MoveAcknowledged`, when emitted on a connection-targeted path, confirms the server received your move but does not reveal anything to others. The current REST submit flow returns `204 No Content`, and the UI must not rely on `MoveAcknowledged` as its only submitted-state signal. `move` is `null` for a player whose round timed out without a submitted move.

---

### `GameCompleted`

Fires when the final round resolves.

```typescript
connection.on("GameCompleted", (data: GameCompletedDto) => { ... });
```

**Payload**: Slim `GameCompletedDto` — not the full `GameStateDto`.

```json
{
  "outcomes": [
    { "playerGuid": "018e...", "result": "Win",  "totalScore": 8 },
    { "playerGuid": "018e...", "result": "Loss", "totalScore": 2 }
  ],
  "isDraw": false
}
```

`result` is one of `"Win"`, `"Loss"`, `"Draw"` for the overall game outcome per player.

---

### `GameAborted`

Fires when a game is cancelled before completion.

```typescript
connection.on("GameAborted", (data: { reason: string }) => { ... });
```

**Payload:**
```json
{ "reason": "LobbyTimeout" }
```

`reason` values: `LobbyTimeout`, `HostLeft`, `MassDisconnect`, `Admin`, `PlayerAbandoned`.

---

### `ParticipantConnectionChanged`

Fires when a participant's WebSocket connection state changes.

```typescript
connection.on("ParticipantConnectionChanged", (data: { playerGuid: string, connected: boolean }) => { ... });
```

**Payload:**
```json
{ "playerGuid": "018e...", "connected": false }
```

A disconnected participant's future rounds will record forfeit moves (no move submitted = 0 points).

---

### `MoveAcknowledged`

Connection-targeted event that fires **only to the submitting client** (not broadcast) when the server has a connection ID for the submitter.

```typescript
connection.on("MoveAcknowledged", (data: { roundNumber: number }) => { ... });
```

Use this as a confirmation signal when available. The REST move endpoint does not require clients to wait for this event; the RPSSL UI uses optimistic submitted state and treats this event as a no-op confirmation.

---

## 4. Sequence Diagrams

### PVE Game Flow

```mermaid
sequenceDiagram
    participant C as Client
    participant HTTP as API (HTTP)
    participant HUB as GameHub (WS)
    participant DB as Database

    C->>HTTP: POST /v2/Games/pve
    HTTP->>DB: Insert game + 2 participants + round 1
    HTTP-->>C: 200 { gameGuid, mode, status: "Active", ... }

    C->>HUB: Connect /hubs/game?access_token=...
    HUB->>DB: SyncUser + GetPlayer
    HUB-->>C: Connected

    C->>HUB: JoinGameGroup(gameGuid)
    HUB-->>C: GameStateDto (round 1 already active)

    C->>HTTP: POST /v2/Games/{gameGuid}/rounds/1/move {move:"Rock"}
    HTTP-->>C: 204 No Content
    HUB->>DB: Insert COMPUTER move (random)
    HUB->>DB: Resolve round 1, update scores
    HUB-->>C: RoundResolved(round=1, moves=[...])
    HUB-->>C: RoundStarted(2)

    Note over C,HUB: Rounds 2–5 repeat

    HUB->>DB: Complete game, write leaderboard
    HUB-->>C: GameCompleted(GameCompletedDto)
```

### PVP Lobby Flow

```mermaid
sequenceDiagram
    participant A as Client A (Alice)
    participant B as Client B (Bob)
    participant HTTP as API (HTTP)
    participant HUB as GameHub (WS)
    participant DB as Database

    A->>HTTP: POST /v2/Games/pvp
    HTTP->>DB: Insert game (Pending) + Alice participant
    HTTP-->>A: 200 { gameGuid, joinToken, joinUrl: API endpoint, lobbyDeadline }
    Note over A: UI derives /play/join/{joinToken} for browser sharing

    A->>HUB: Connect + JoinGameGroup(gameGuid)
    HUB-->>A: GameStateDto (status=Pending)

    B->>HTTP: POST /v2/Games/join/{joinToken}
    HTTP->>DB: Insert Bob participant
    HTTP->>DB: Update game status → Active, insert round 1
    HTTP-->>B: 200 { gameGuid, mode, status: "Active", totalRounds, ... }

    HUB-->>A: GameStarted(GameStartedDto)
    HUB-->>A: RoundStarted(1, deadlineAt)

    B->>HUB: Connect + JoinGameGroup(gameGuid)
    HUB-->>B: GameStateDto (status=Active, round=1)

    par Alice submits
        A->>HTTP: POST /v2/Games/{gameGuid}/rounds/1/move {move:"Rock"}
        HTTP-->>A: 204 No Content
    and Bob submits
        B->>HTTP: POST /v2/Games/{gameGuid}/rounds/1/move {move:"Scissors"}
        HTTP-->>B: 204 No Content
    end

    HUB->>DB: Resolve round 1 (Alice wins)
    HUB-->>A: RoundResolved(moves=[Rock vs Scissors], scores=[...])
    HUB-->>B: RoundResolved(moves=[Rock vs Scissors], scores=[...])
    HUB-->>A: RoundStarted(2)
    HUB-->>B: RoundStarted(2)

    Note over A,HUB: Rounds 2–5 continue...

    HUB-->>A: GameCompleted(GameCompletedDto)
    HUB-->>B: GameCompleted(GameCompletedDto)
```

---

## 5. Reconnect Flow

If the WebSocket drops during a game:

1. **Re-connect** the hub (`connection.start()` with `withAutomaticReconnect()` handles this automatically).
2. **Re-join the group**: call `JoinGameGroup(gameGuid)` — this returns a full `GameStateDto` reflecting the current game state and is required before future group events will be received.
3. **Fallback only**: if the hub cannot be restored but HTTP is available, call `GET /v2/Games/{gameGuid}/state` to render the current state without live events. This does not subscribe to the SignalR group.

The server fires `ParticipantConnectionChanged(connected: false)` to other participants when a disconnect is detected, and `ParticipantConnectionChanged(connected: true)` when the player reconnects.

---

## 6. Move Secrecy

During an active round:
- The server records each move in `round_moves` but does **not** broadcast it to other participants.
- Only `MoveAcknowledged`, when available on a connection-targeted path, is sent to the submitting client.
- `RoundResolved` reveals all moves simultaneously when either all participants have submitted or the timer expires.

This prevents clients from reading the WebSocket stream to gain an unfair advantage before the round closes.

---

## 7. Timer and Forfeit Behaviour

Each round has a `deadline_at` timestamp (`now + Game:RoundTimeoutSeconds`, default 10 seconds). The server-side `GameTimerSweeperService` checks every `Game:TimerSweeperIntervalMs` (default 1 second) for rounds past their deadline.

When a round expires:
- Players who have not submitted receive a forfeit `round_moves` row: `move=NULL`, `points_earned=0`, `round_result=Loss`.
- The round is resolved normally.
- `RoundResolved` is broadcast.

Clients should display a local countdown from `deadline` (from `RoundStarted`) as a UX aid, but must not rely on it for game logic — the server's clock is authoritative.
