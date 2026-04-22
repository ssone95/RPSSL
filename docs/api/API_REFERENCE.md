# API Reference — RPSSL

> **Navigation**: [Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [SignalR Guide](SIGNALR_GUIDE.md) · [Game Rules](../GAME_RULES.md) · [Database](../DATABASE.md)

> 📊 **Interactive API Overview**: [docs/diagrams/api-overview.html](../diagrams/api-overview.html)
> 📄 **OpenAPI Snapshot**: [swagger-snapshot.json](swagger-snapshot.json)

---

## 1. Authentication

RPSSL uses Keycloak as the identity provider. All authenticated endpoints require a JWT bearer token.

### Obtaining a token

**Production / UI (PKCE flow):**

The frontend uses the `rpsls-ui` Keycloak client with PKCE. No client secret. The Keycloak authorization URL is:

```text
http://localhost:8080/realms/rpsls/protocol/openid-connect/auth
  ?client_id=rpsls-ui
  &response_type=code
  &redirect_uri=YOUR_REDIRECT_URI
  &code_challenge=...
  &code_challenge_method=S256
```

**Local development (password grant):**

```bash
curl -s -X POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=rpsls-ui" \
  -d "username=YOUR_USERNAME" \
  -d "password=YOUR_PASSWORD" \
  | jq -r .access_token
```

### Using the token

Add to every request:

```http
Authorization: Bearer <access_token>
```

### Token structure

The API reads the following claims from the decoded JWT:

| Claim | Source | Used for |
|-------|--------|---------|
| `sub` | Standard | Keycloak user identity (`users.external_id`) |
| `preferred_username` | Standard | Stored in `users.username` |
| `email` | Standard | Stored in `users.email` |
| `realm_access.roles` | Keycloak | Mapped to `ClaimTypes.Role`; drives `rpsls-user` / `rpsls-admin` policies |

> **Note on claim names**: `JwtBearerOptions.MapInboundClaims = false` is set, so claims are stored under their **raw JWT names** exactly as shown above. .NET's default behaviour of renaming `sub` to `ClaimTypes.NameIdentifier` is suppressed. See [ADR-0012](../adr/ADR-0012-map-inbound-claims-false.md).

---

## 2. Versioning

| Version | Prefix | Auth | Status |
|---------|--------|------|--------|
| v1 | `/v1/` | None | **Frozen** — anonymous quickplay only. No new endpoints will be added. |
| v2 | `/v2/` | JWT Bearer | **Active** — full authenticated surface. Default version. |

URL-segment versioning. No query param or header versioning.

---

## 3. v1 Endpoints (anonymous quickplay)

No authentication required. These endpoints do not persist anything to the database.

### `GET /v1/game/choices`

Returns all valid moves.

**Response `200`:**
```json
[
  { "id": 1, "name": "Rock" },
  { "id": 2, "name": "Paper" },
  { "id": 3, "name": "Scissors" },
  { "id": 4, "name": "Lizard" },
  { "id": 5, "name": "Spock" }
]
```

### `GET /v1/game/choice`

Returns a single randomly selected move (calls the external random number service).

**Response `200`:**
```json
{ "id": 3, "name": "Scissors" }
```

### `POST /v1/game/play`

Play one anonymous round against the computer.

**Request body:**
```json
{ "player": 1 }
```
`player` is the move ID (1–5).

**Response `200`:**
```json
{
  "results": "win",
  "player": 1,
  "computer": 4
}
```
`results` is one of `"win"`, `"lose"`, `"tie"`.

---

## 4. v2 Endpoints

All v2 endpoints require `Authorization: Bearer <token>` unless noted.

### Endpoint summary

| Group | Method | Route | Auth | Description |
|-------|--------|-------|------|-------------|
| Users | `GET` | `/v2/Users/me` | `rpsls-user` | Current user, player profile, and active game. |
| Users | `POST` | `/v2/Users/me/deactivate` | `rpsls-user` | Deactivate current user account. |
| Users | `POST` | `/v2/Users/me/reactivate` | `rpsls-user` | Reactivate current user account. |
| Players | `POST` | `/v2/Players/me/profile` | `rpsls-user` | Ensure a player profile exists. |
| Players | `PATCH` | `/v2/Players/me/profile` | `rpsls-user` | Update current player's display name. |
| Players | `POST` | `/v2/Players/me/deactivate` | `rpsls-user` | Deactivate current player profile. |
| Players | `POST` | `/v2/Players/me/reactivate` | `rpsls-user` | Reactivate current player profile. |
| Games | `POST` | `/v2/Games/pve` | `rpsls-user` | Start an active PVE game. |
| Games | `POST` | `/v2/Games/pvp` | `rpsls-user` | Create a two-player pending lobby. |
| Games | `POST` | `/v2/Games/multiplayer` | `rpsls-user` | Create a 3–9-player pending lobby. |
| Games | `POST` | `/v2/Games/join/{joinToken}` | `rpsls-user` | Join a pending lobby by token. |
| Games | `POST` | `/v2/Games/{gameGuid}/leave` | `rpsls-user` | Explicitly leave a game. |
| Games | `POST` | `/v2/Games/{gameGuid}/rounds/{roundNumber}/move` | `rpsls-user` | Submit one move for the active round. |
| Games | `GET` | `/v2/Games/{gameGuid}/state` | `rpsls-user` | Current game snapshot for room load/recovery. |
| Leaderboard | `GET` | `/v2/Leaderboard/{mode}/{top?}` | `rpsls-user` | Top leaderboard rows for a mode. |
| Leaderboard | `GET` | `/v2/Leaderboard/{mode}/scoreboard` | `rpsls-user` | Latest completed matches for a mode. |
| Leaderboard | `POST` | `/v2/Leaderboard/reset` | `rpsls-admin` | Reset one leaderboard mode. |
| Admin | `POST` | `/v2/admin/users/{userGuid}/ban` | `rpsls-admin` | Ban a user. |
| Admin | `POST` | `/v2/admin/users/{userGuid}/unban` | `rpsls-admin` | Unban a user. |
| Admin | `POST` | `/v2/admin/players/{playerGuid}/suspend` | `rpsls-admin` | Suspend a player until a timestamp. |
| Admin | `POST` | `/v2/admin/players/{playerGuid}/unsuspend` | `rpsls-admin` | Unsuspend a player. |

---

### Users

#### `GET /v2/Users/me`

Returns the current user's full profile including their player profile and any active game.

**Auth**: `rpsls-user`

**Response `200`:**
```json
{
  "user": {
    "userGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5b",
    "username": "alice",
    "email": "alice@example.com",
    "isBanned": false
  },
  "player": {
    "playerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5c",
    "displayName": "AliceGamer",
    "isSuspended": false,
    "suspendedUntil": null
  },
  "activeGame": null
}
```

`player` is `null` if the player has never called `POST /v2/Players/me/profile`.

`activeGame` is `null` when the user has no active game, otherwise:
```json
{
  "gameGuid": "018e1a2b-...",
  "mode": "Pvp",
  "status": "Active",
  "totalRounds": 5,
  "startedAt": "2026-04-24T12:00:00Z"
}
```

**Errors:** `401` — missing or invalid token. `403` — user is banned.

---

#### `POST /v2/Users/me/deactivate`

Self-deactivate the user account. Hides the user and their player from all game surfaces and leaderboards. Reversible.

**Auth**: `rpsls-user`

**Request body:** none.

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/Users/me/reactivate`

Reactivate a previously deactivated account.

**Auth**: `rpsls-user`

**Response `204 No Content`:** Empty body.

---

### Players

#### `POST /v2/Players/me/profile`

Ensure the current user has a player profile. If no player row exists, it is created using the current username as the initial display name. If one exists, it is returned unchanged.

**Auth**: `rpsls-user`

**Request body:** none.

**Response `200 OK`:**
```json
{
  "playerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5c",
  "displayName": "alice",
  "email": "alice@example.com",
  "isSuspended": false,
  "suspendedUntil": null
}
```

---

#### `PATCH /v2/Players/me/profile`

Update the current player's display name. The profile must already exist; use `POST /v2/Players/me/profile` for silent bootstrap.

**Auth**: `rpsls-user`

**Request body:**
```json
{ "displayName": "AliceGamer" }
```

**Validation:** `displayName` required, 2–64 chars.

**Response `200 OK`:**
```json
{
  "playerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5c",
  "displayName": "AliceGamer",
  "email": "alice@example.com",
  "isSuspended": false,
  "suspendedUntil": null
}
```

**Errors:** `400` — validation failed. `403` — user is banned or suspended. `404` — profile does not exist.

---

#### `POST /v2/Players/me/deactivate`

Self-deactivate the player profile. Hides from `vw_leaderboard`. Reversible via reactivate.

**Auth**: `rpsls-user`

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/Players/me/reactivate`

Reactivate a previously deactivated player profile.

**Auth**: `rpsls-user`

**Response `204 No Content`:** Empty body.

---

### Games

#### `POST /v2/Games/pve`

Start a new PVE game immediately. A second participant (COMPUTER, `player_id=1`) is automatically added. Round 1 starts immediately.

**Auth**: `rpsls-user`

**Request body:** none.

**Response `200 OK`:**
```json
{
  "gameGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5b",
  "mode": "Pve",
  "status": "Active",
  "totalRounds": 5,
  "joinToken": null,
  "lobbyDeadline": null,
  "startedAt": "2026-04-24T12:00:00Z"
}
```

**Errors:**
- `403` — banned, suspended, or no player profile.
- `409 Conflict` — player already has an active or pending game (`active_game_exists`).

---

#### `POST /v2/Games/pvp`

Create a PVP lobby. Returns a `joinToken`; the frontend builds browser share links as `/play/join/{joinToken}`. The game auto-starts when the second player joins.

**Auth**: `rpsls-user`

**Request body:** none.

**Response `200 OK`:**
```json
{
  "gameGuid": "018e...",
  "joinToken": "018e...",
  "joinUrl": "http://localhost:5144/v2/games/join/018e...",
  "lobbyDeadline": "2026-04-24T12:02:00Z"
}
```

The response is the `LobbyDto` directly (not wrapped). `joinToken` is canonical. The API `joinUrl` field may point at the REST join endpoint; browser share links must be generated by the UI as `/play/join/{joinToken}`, which then performs `POST /v2/Games/join/{joinToken}`. Navigate the creator to `/play/room/:gameGuid` and show the frontend share URL there.

**Errors:** `403`, `409 Conflict`.

---

#### `POST /v2/Games/multiplayer`

Create a multiplayer lobby (3–9 players). Returns a `joinToken` for frontend share links. Auto-starts when `expectedPlayers` count is reached.

**Auth**: `rpsls-user`

**Request body:**
```json
{ "expectedPlayers": 4 }
```

**Validation:** `expectedPlayers` 3–9 (inclusive).

**Response `200 OK`:** Same flat `LobbyDto` shape as PVP response.

**Errors:** `400` validation, `403`, `409 Conflict`.

---

#### `POST /v2/Games/join/{joinToken}`

Join an existing lobby using its join token. Browser users normally arrive through `/play/join/{joinToken}` in the UI; that route calls this API endpoint with `POST`.

**Auth**: `rpsls-user`

**Path param:** `joinToken` — UUID from the lobby's `joinToken` field.

**Request body:** none.

**Response `200`:** The response is the DTO directly (not wrapped). Two possible shapes:

**If the join filled the lobby** (game transitioned to `Active`) — `GameStarted` SignalR event is broadcast to all participants:
```json
{
  "gameGuid": "018e...",
  "mode": "Pvp",
  "status": "Active",
  "totalRounds": 5,
  "joinToken": null,
  "lobbyDeadline": null,
  "startedAt": "2026-04-24T12:00:30Z"
}
```

**If the lobby is still waiting** (multiplayer, not yet full) — returns `LobbyDto`, same shape as `POST /v2/Games/multiplayer`.

**Errors:** `403`, `404 game_not_found` — token not found, `409 Conflict` — lobby expired, lobby full, own lobby, not pending, or already in another active/pending game. `active_game_exists` includes an `activeGame` payload that the UI should use for Resume.

---

#### `POST /v2/Games/{gameGuid}/leave`

Explicitly leave a game. Sets `left_at` and connection state on the participant row, but does not release the one-active-game constraint. The player may rejoin the same non-terminal game until it is `Completed` or `Aborted`, and cannot start/join a different game in the meantime. Browser refresh and SignalR reconnect should not call this endpoint.

**Auth**: `rpsls-user`

**Path param:** `gameGuid` — the game's UUID.

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/Games/{gameGuid}/rounds/{roundNumber}/move`

Submit a move for a specific round.

**Auth**: `rpsls-user`

**Path params:**
- `gameGuid` — the game's UUID.
- `roundNumber` — 1-based round index.

**Request body:**
```json
{ "move": "Rock" }
```

Valid `move` values: `"Rock"`, `"Paper"`, `"Scissors"`, `"Lizard"`, `"Spock"`.

**Response `204 No Content`:** Empty body.

When all connected players have submitted, `RoundResolved` is broadcast to all participants. `MoveAcknowledged` is a connection-targeted SignalR event and is not required for the current REST submit flow; clients should not rely on it as the only source of submitted-state UX.

**Errors:**
- `400` — invalid move value.
- `403` — banned, suspended, not a participant.
- `404` — game or round not found.
- `409 Conflict` — wrong round, round not accepting moves, round deadline passed, or move already submitted for this round (`move_already_submitted`).

---

#### `GET /v2/Games/{gameGuid}/state`

Returns the current state of a game. On SignalR reconnect, clients must call `JoinGameGroup(gameGuid)` first because that re-subscribes to group events; this HTTP endpoint is a fallback snapshot only.

**Auth**: `rpsls-user`

**Path param:** `gameGuid`.

**Response `200`:**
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
    "roundNumber": 3,
    "deadlineAt": "2026-04-24T12:00:10Z"
  },
  "participants": [
    {
      "playerGuid": "018e...",
      "displayName": "AliceGamer",
      "totalScore": 4,
      "roundsWon": 2,
      "roundsLost": 0,
      "roundsDrawn": 1,
      "matchResult": "Pending",
      "isConnected": true
    }
  ]
}
```

`currentRound` is `null` when the game is `Pending` or `Completed`. `joinToken` and `joinUrl` are populated only for `Pending` lobbies; they are `null` for PVE and for games that have already started. `lobbyDeadlineUtc` is `null` for PVE and for games that have already started. Current `GameStateDto` does not include resolved-round history; clients rehydrate the current scoreboard and round from this snapshot.

---

### Leaderboard

#### `GET /v2/Leaderboard/{mode}/{top?}`

Returns the top-N leaderboard for a game mode. **Requires authentication** (`rpsls-user` role — `Authorization: Bearer <token>`).

**Path params:**
- `mode` — `"Pve"`, `"Pvp"`, or `"PvpMultiplayer"`.
- `top` — max results to return, default `10`.

**Response `200`:**
```json
[
  {
    "rank": 1,
    "playerGuid": "018e...",
    "username": "alice",
    "displayName": "AliceGamer",
    "totalPoints": 42,
    "totalWins": 8,
    "totalLosses": 2,
    "totalDraws": 1,
    "gamesPlayed": 11
  }
]
```

Ordered by `totalPoints DESC`, then `totalWins DESC`. Excludes inactive/banned players.

---

#### `GET /v2/Leaderboard/{mode}/scoreboard`

Returns at most the latest 10 completed games or matches for a game mode after that mode's latest leaderboard reset cutoff. **Requires authentication** (`rpsls-user` role — `Authorization: Bearer <token>`).

**Path params:**
- `mode` — `"Pve"`, `"Pvp"`, or `"PvpMultiplayer"`.

**Response schema:**

| Field | Type | Description |
|-------|------|-------------|
| `gameGuid` | `uuid` | External game identifier. |
| `mode` | `GameMode` | `"Pve"`, `"Pvp"`, or `"PvpMultiplayer"`. |
| `completedAt` | ISO-8601 datetime | When the game reached `Completed`. |
| `result` | `MatchResult` | `"Win"` when exactly one participant won; `"Draw"` when the match is drawn. |
| `winnerPlayerGuid` | `uuid \| null` | Winning participant GUID, or `null` for draws. |
| `participants[]` | array | Participants ordered by seat. |
| `participants[].playerGuid` | `uuid` | External player identifier. |
| `participants[].username` | string | Current username for display fallback. |
| `participants[].displayName` | `string \| null` | Player-chosen display name. |
| `participants[].seat` | number | Seat order within the game. |
| `participants[].finalScore` | number | Final cumulative game score. |
| `participants[].result` | `MatchResult` | Participant's `"Win"`, `"Loss"`, or `"Draw"` result. |

**Response `200`:**
```json
[
  {
    "gameGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5d",
    "mode": "Pvp",
    "completedAt": "2026-04-24T12:30:00Z",
    "result": "Win",
    "winnerPlayerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5c",
    "participants": [
      {
        "playerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5c",
        "username": "alice",
        "displayName": "AliceGamer",
        "seat": 1,
        "finalScore": 8,
        "result": "Win"
      },
      {
        "playerGuid": "018e1a2b-3c4d-7e5f-8a9b-0c1d2e3f4a5e",
        "username": "bob",
        "displayName": "Bob",
        "seat": 2,
        "finalScore": 4,
        "result": "Loss"
      }
    ]
  }
]
```

Rows are completed games, not rounds. Ordering is `completedAt DESC`. Participants are ordered by seat. Drawn games return `"result": "Draw"` and `"winnerPlayerGuid": null`. PVE rows include the seeded COMPUTER participant. The read is filtered to games completed after the latest `leaderboard_resets.reset_at` for the selected mode.

**Errors:** `400` — invalid mode route segment. `401` — missing or invalid token. `403` — user lacks `rpsls-user`.

---

#### `POST /v2/Leaderboard/reset`

Admin reset: flips `is_active=false` on all leaderboard rows for the given mode. An audit row is written to `leaderboard_resets`. The same reset timestamp is also the scoreboard cutoff for that mode; no separate scoreboard reset endpoint exists.

**Auth**: `rpsls-admin`

**Request body:**
```json
{
  "gameMode": "Pvp",
  "reason": "Season 1 ended"
}
```

**Response `204 No Content`:** Empty body.

---

### Admin

#### `POST /v2/admin/users/{userGuid}/ban`

Permanently ban a user. The user will receive `403 user_banned` on any subsequent authenticated request.

**Auth**: `rpsls-admin`

**Path param:** `userGuid` — the user's UUID (from `users.guid`).

**Request body:**
```json
{ "reason": "Cheating" }
```

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/admin/users/{userGuid}/unban`

Revoke a permanent ban.

**Auth**: `rpsls-admin`

**Path param:** `userGuid`.

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/admin/players/{playerGuid}/suspend`

Temporarily suspend a player. The player cannot start or join games until `suspendedUntil`. Suspension is checked lazily on each gameplay request and cleared if expired.

**Auth**: `rpsls-admin`

**Path param:** `playerGuid` — the player's UUID (from `players.guid`).

**Request body:**
```json
{
  "suspendedUntil": "2026-05-01T00:00:00Z",
  "reason": "Unsportsmanlike conduct"
}
```

**Validation:** `suspendedUntil` must be in the future.

**Response `204 No Content`:** Empty body.

---

#### `POST /v2/admin/players/{playerGuid}/unsuspend`

Lift a suspension early.

**Auth**: `rpsls-admin`

**Path param:** `playerGuid`.

**Response `204 No Content`:** Empty body.

---

## 5. Error Format

Most domain errors return a JSON envelope:

```json
{
  "error": "snake_case_error_code",
  "message": "Human-readable description"
}
```

`409 active_game_exists` preserves the active game payload so clients can render a Resume action without issuing another lookup:

```json
{
  "error": "active_game_exists",
  "message": "Player already has an active or pending game.",
  "activeGame": {
    "gameGuid": "018e...",
    "mode": "Pvp",
    "status": "Active",
    "totalRounds": 5,
    "startedAt": "2026-04-24T12:00:00Z"
  }
}
```

Validation failures use the shared validation response shape:

```json
{
  "isSuccess": false,
  "message": "Validation Failed",
  "data": {
    "DisplayName": [
      {
        "propertyName": "DisplayName",
        "errorCode": "NotEmptyValidator",
        "errorMessage": "Display name must not be empty."
      }
    ]
  },
  "statusCode": "BadRequest"
}
```

### Error Code Table

| HTTP | Error code | Condition |
|------|-----------|-----------|
| `400` | `validation_failed` | Request body failed FluentValidation |
| `400` | `invalid_move` | Move value not in `[Rock, Paper, Scissors, Lizard, Spock]` |
| `409` | `wrong_round` | Move submitted for a round other than the current round |
| `409` | `round_not_accepting_moves` | Current round is not waiting for moves |
| `409` | `round_deadline_passed` | Current round deadline has already passed |
| `401` | `unauthorized` | Missing or invalid JWT token |
| `403` | `user_banned` | The requesting user is permanently banned |
| `403` | `player_suspended` | The requesting player is currently suspended |
| `403` | `player_not_found` | User has no player profile for gameplay (call `POST /v2/Players/me/profile` first) |
| `403` | `not_a_participant` | Player is not a participant in the requested game |
| `403` | `forbidden` | General authorization failure |
| `404` | `game_not_found` | No game exists with the given GUID, or no active lobby matches the join token |
| `404` | `round_not_found` | No round exists with the given number |
| `404` | `user_not_found` | Admin action: target user not found |
| `404` | `player_not_found` | Admin action: target player not found |
| `409` | `active_game_exists` | Player already has an active or pending game; response includes `activeGame` |
| `409` | `game_not_pending` | Join token belongs to a game that is no longer accepting players |
| `409` | `cannot_join_own_game` | Lobby initiator tried to join through their own token |
| `409` | `move_already_submitted` | Move already recorded for this player+round |
| `409` | `lobby_full` | Lobby has reached its `expectedPlayers` count |
| `409` | `lobby_expired` | Lobby passed its `lobbyDeadline` |
| `500` | `internal_error` | Unhandled server error |
