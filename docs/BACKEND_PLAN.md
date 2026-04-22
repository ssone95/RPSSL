# Plan: RPSLS Backend Implementation

> **Navigation**: [Index](INDEX.md) · [Architecture](ARCHITECTURE.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [Game Rules](GAME_RULES.md)

This document is the technical plan for the RPSSL backend. It is the bridge between [GAMEPLAY_PLAN.md](./GAMEPLAY_PLAN.md) (behavioral rules) and [DB_SCHEMA_PLAN.md](./DB_SCHEMA_PLAN.md) (storage). It covers the **API surface, real-time transport, services, repositories, timer scheduler, auth/JIT user provisioning, and ordering / concurrency rules** needed to implement the gameplay rules end-to-end.

Out of scope for this document: UI implementation (see `rpssl-ui/`), specific infrastructure provisioning, observability/metrics.

---

## 0. Anchor decisions (locked)

These shape every section that follows. Any change here forces a rewrite of large parts of the plan.

| Decision | Choice |
|---|---|
| Real-time transport for v2 game/lobby/round events | **SignalR Hub** (`/hubs/game`) over WebSockets |
| Lobby & round timer mechanism | **DB-polling sweeper** `IHostedService`, ticking every **1 second** |
| Deployment topology assumed by this plan | **Single API instance** (no SignalR backplane, no distributed lock service) |
| v1 endpoint policy | **`POST /v1/game/play` is FROZEN.** No behavioral, contract, auth, or persistence changes. v1 remains anonymous, stateless, single-round PVE quickplay. |
| v2 endpoint policy | **Gameplay, profile, leaderboard, and admin v2 endpoints require authentication.** Authorization is by Keycloak role (`rpsls-user` for gameplay/profile/leaderboard, `rpsls-admin` for admin actions). The registration stub is the only anonymous v2 route and lives at `/api/v2/Auth/register`. |
| JIT user provisioning | **JWT claims + Keycloak Admin API lookup** on first sight of an `external_id` |
| Move secrecy in PVP / multiplayer | **Blind submit**, simultaneous reveal at round resolution |
| Lobby join links | **Opaque UUID `joinToken`** stored on `games.join_token`; browser-share links are frontend `/play/join/{joinToken}` URLs |
| Move re-submission | **First submission is final** — repeat submissions return `409 Conflict` |
| Lobby-timeout / mass-disconnect default loss | Writes to **both** `player_stats` *and* `leaderboard` (`losses++`, `games_played++`, 0 points) |

---

## 1. Architectural rules (non-negotiable)

These match the conventions already used in `RPSSL.Core`, `RPSSL.Application`, and `RPSSL.Infrastructure`. New code must follow them.

- **No comments in code.** No `///` XML docs, no `//` line comments, no `/* */` blocks in C#. No `--` comments in SQL. Names must carry the meaning.
- **Entities live in `RPSSL.Core/Entities/`** under `Common/`, `Users/`, `Players/`, `Games/`, `Leaderboard/`. Entities never appear in `Application` or `Infrastructure`.
- **Response DTOs live in `RPSSL.Core/DTOs/`** (pure records). They are the public contract of services. Request models with `FluentValidation` validators live in `RPSSL.Infrastructure/Models/` (they depend on FluentValidation). No `*V2` suffix in any class or namespace name.
- **Services return DTOs at the facade boundary, never entities.** Entity↔DTO mapping is done inside service/facade implementations (`RPSSL.Application`), not in controllers. Controllers only call service methods and return the resulting DTO directly.
- **Route parameters over query parameters for required discriminators.** `/v2/leaderboard/{mode}/{top?}` not `/v2/leaderboard?mode=Pve&top=10`. Query parameters are only for optional, unordered filters.
- **User sync happens once per request via `UserSyncMiddleware`**, not per service call. After authentication middleware runs, `UserSyncMiddleware` calls `IUserSyncService.SyncCurrentUserAsync` once and populates the scoped `ICurrentUserContext`. Services inject `ICurrentUserContext` (read-only) instead of calling `IUserSyncService` directly. `ICurrentUserContextSetter` is only injected by the middleware to set the context. In the SignalR hub, sync happens once in `OnConnectedAsync` and the resolved IDs are stored in `Context.Items`.
- **Repository & service interfaces live in `RPSSL.Infrastructure/Abstractions/`** under the appropriate sub-folder:
  - `Abstractions/Repositories/` — `IBaseRepository<T>`
  - `Abstractions/Common/` — `IHttpApiClient`, `IPasswordHashProvider`, `ICurrentUser`
  - `Abstractions/External/` — anything that calls a third-party HTTP service (`IRandomProvider`, `IKeycloakAdminClient`)
- **`ICurrentUser` implementation lives in `RPSSL.Api/Infrastructure/CurrentUser.cs`** (not `RPSSL.Application`) because it wraps `IHttpContextAccessor`, an ASP.NET Core concern. The interface stays in `RPSSL.Infrastructure/Abstractions/Common/`. This is the only deliberate exception to the "all implementations in Application" rule.
- **`KeycloakAdminClient`** follows the same `AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>` pattern as `DistributedRandomProvider` — typed `HttpClient` injection, registered via `AddHttpClient` in `DependencyInjection.cs`. No `IHttpApiClient` usage; HTTP calls are made directly through the injected `HttpClient`.
  - `Abstractions/Game/` — `IGameRepository`, `IGameParticipantRepository`, `IRoundRepository`, `IRoundMoveRepository`, `ILeaderboardRepository`, `ILeaderboardResetRepository`, `IGameProvider`, `IGameOrchestrator`, `IGamePersistenceService`, `IRandomChoiceProvider`, `IPlayRoundResultFactory`, `IGameClock`, `IGameNotifier`
  - `Abstractions/Players/` — `IPlayerRepository`, `IPlayerStatsRepository`, `IPlayerProfileService`
  - `Abstractions/Users/` — `IUserRepository`, `IUserSyncService`
- **Implementations live in `RPSSL.Application/Services/`** (services), `RPSSL.Application/Data/Database/Repositories/` (Dapper repos), `RPSSL.Application/External/` (HTTP clients), `RPSSL.Api/Hubs/` (SignalR), `RPSSL.Api/HostedServices/` (background services), **`RPSSL.Api/Infrastructure/`** (`CurrentUser` — ASP.NET Core accessor wrapper, the only implementation housed in the Api project rather than Application).
- **Enums** in `RPSSL.Core/Enums/GameEnums.cs`. Persisted as `smallint`. Always reference the enum at the call site, never an integer literal.
- **Exceptions** in `RPSSL.Core/Exceptions/` (`ForbiddenException`, `NotFoundException`, `DomainException`, plus the new `ConflictException`). Mapped centrally by [`GlobalErrorHandler`](../rpssl-api/RPSSL/src/RPSSL.Api/Middlewares/GlobalErrorHandler.cs).
- **Gameplay gate state is backend-owned.** The UI must not pre-fetch or maintain complex gameplay eligibility state to decide whether a player can start or join a game. The backend is authoritative for active-game conflicts and player suspension. Start/join endpoints return structured errors that the UI can render directly.
- **Repositories are single-table.** Each repository owns CRUD for exactly one table. No multi-table writes inside a repository method.
- **Single transaction** for any multi-table write that crosses the game/round boundary (round resolve, game completion, lobby abort). The **service layer** (e.g., `IGameOrchestrator`) is responsible for transaction management when coordinating across repositories.

---

## 2. Versioning policy

### v1 — frozen

`POST /v1/game/play`, `GET /v1/game/choices`, `GET /v1/game/choice` keep their **exact current behavior, contract, auth posture (anonymous), and code path**. They are not migrated to the unified game model and they do not write to `games`, `rounds`, `player_stats`, or `leaderboard`. They are an anonymous quickplay surface used by the existing UI mock and any future "try without signing in" entry point.

The v1 controller MUST NOT be modified by any work in this plan beyond mechanical refactoring that preserves I/O exactly. This is enforced via the existing `RPSSL.Api.Tests/GameControllerTests` suite, which becomes a regression gate.

### v2 — the real game

Everything described from §3 onward is the authenticated v2 gameplay surface. Controllers are `[Authorize(Policy = RpsslPolicies.RequireUser)]` or `[Authorize(Policy = RpsslPolicies.RequireAdmin)]` where noted. v2 PVE, PVP, and multiplayer share one code path through `IGameOrchestrator` + `IGamePersistenceService`.

---

## 3. Game mode model

Three modes in the `GameMode` enum (`Pve=0`, `Pvp=1`, `PvpMultiplayer=2`). All modes share the same lifecycle (`Pending → Active → Completed | Aborted`), the same scoring (`+2/+1/0`), the same persistence path, and the same SignalR event protocol. The only differences are who fills each seat and how moves arrive:

| Aspect | PVE | PVP | Multiplayer |
|---|---|---|---|
| Initial status | `Active` (no lobby) | `Pending` | `Pending` |
| Seats | 2: human + COMPUTER (`players.id=1`) | 2: two humans | 2..9 humans |
| `expected_players` | 2 | 2 | host-chosen 2..9 |
| `lobby_deadline` | `NULL` | `now + 2 min` | `now + 2 min` |
| `join_token` | `NULL` | UUID | UUID |
| Computer move source | `IRandomChoiceProvider` at round resolution time | n/a | n/a |
| SignalR group | `game:{guid}` (single subscriber) | `game:{guid}` | `game:{guid}` |

### PVE computer move

The COMPUTER's choice is produced by `IRandomChoiceProvider`, implemented by `RandomChoiceProvider` in `RPSSL.Application`:

```csharp
var randomNum = await _randomProvider.Next(1, 100, inclusive: true, cancellationToken);
var randomChoice = 1 + (randomNum % 5 + 5) % 5;
```

`IRandomProvider` (in `Abstractions/External/`) calls the external random-number API. The mapping `1 + (n % 5 + 5) % 5` is uniform over `[1,5]`. The COMPUTER move is **drawn at round resolution time**, not at round start, so the human can never observe it before committing.

---

## 4. Repository interfaces (Phase R)

All under `RPSSL.Infrastructure/Abstractions/`. Implemented as Dapper repositories deriving from `BaseRepository<T>` ([`BaseRepository.cs`](../rpssl-api/RPSSL/src/RPSSL.Application/Data/Database/Repositories/BaseRepository.cs)) under `RPSSL.Application/Data/Database/Repositories/`.

### Users

- `IUserRepository`
  - `Task<UserEntity?> GetByExternalIdAsync(Guid externalId, CancellationToken)`
  - `Task<UserEntity?> GetByGuidAsync(Guid guid, CancellationToken)`
  - `Task<UserEntity> UpsertAsync(UserEntity entity, CancellationToken)` — `INSERT … ON CONFLICT (external_id) DO UPDATE SET username, email, updated_at` (RETURNING the row)
  - `Task<UserEntity> SetBanAsync(int id, bool banned, string? reason, int? bannedByUserId, CancellationToken)`
  - `Task<UserEntity> SetInactiveAsync(int id, bool inactive, CancellationToken)`

### Players

- `IPlayerRepository`
  - `Task<PlayerEntity?> GetByIdAsync(int id, CancellationToken)` — internal service use for player-id based gameplay gates; returns inactive rows so `GuardPlayableAsync` can reject them explicitly.
  - `Task<PlayerEntity?> GetByUserIdAsync(int userId, CancellationToken)`
  - `Task<PlayerEntity?> GetByGuidAsync(Guid guid, CancellationToken)`
  - `Task<PlayerEntity> CreateForUserAsync(int userId, string? displayName, CancellationToken)`
  - `Task<PlayerEntity> UpdateDisplayNameAsync(int id, string displayName, CancellationToken)` — targeted UPDATE of `display_name` only; used by `PATCH /v2/players/me/profile`.
  - `Task<PlayerEntity> SetSuspensionAsync(int id, bool suspended, DateTime? until, string? reason, int? bySuperUserId, CancellationToken)`
  - `Task<PlayerEntity> SetInactiveAsync(int id, bool inactive, CancellationToken)`
- `IPlayerStatsRepository`
  - `Task<PlayerStatsEntity> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, CancellationToken)` — `INSERT … ON CONFLICT (player_id, game_mode) DO UPDATE` incrementing the right counter.

### Games / lobby / rounds

- `IGameRepository`
  - `Task<GameEntity> CreateAsync(GameEntity entity, CancellationToken)` — inserts the `games` row only. Participant seating is handled by the service layer after game creation.
  - `Task<GameEntity?> GetByIdAsync(int id, CancellationToken)` — internal service use (internal `int` ID, never on the wire).
  - `Task<GameEntity?> GetByGuidAsync(Guid guid, CancellationToken)`
  - `Task<GameEntity?> GetByJoinTokenAsync(Guid joinToken, CancellationToken)`
  - `Task<IReadOnlyList<GameEntity>> GetExpiredLobbiesAsync(DateTime nowUtc, CancellationToken)` — `WHERE status = Pending AND lobby_deadline <= nowUtc`. Used by the lobby sweeper.
  - `Task<int> StartAsync(int gameId, DateTime startedAt, CancellationToken)` — flips `status: Pending→Active`, sets `started_at`, clears `lobby_deadline` and `join_token`.
  - `Task<int> AbortAsync(int gameId, AbortReason reason, CancellationToken)` — flips to `Aborted` with `abort_reason`.
  - `Task<int> CompleteAsync(int gameId, bool isDraw, DateTime completedAt, CancellationToken)`.
  - `Task<IReadOnlyList<PlayerEntity>> GetPlayersForGameAsync(int gameId, CancellationToken)` — JOIN `game_participants → players` for the given `game_id`; returns `PlayerEntity` list ordered by `seat_number`. Used by `GamePersistenceService` to resolve `int playerId → Guid` mappings needed by `MoveProcessingEngine`.
- `IGameParticipantRepository`
  - `Task<GameParticipantEntity> AddAsync(int gameId, int playerId, short seat, CancellationToken)` — used when a player is seated: immediately after `IGameRepository.CreateAsync` in PVE, or when a joiner enters a `Pending` lobby.
  - `Task<GameEntity?> GetActiveGameForPlayerAsync(int playerId, CancellationToken)` — returns the active/pending `games` row where the player is seated and `status IN (Pending, Active)`, regardless of `left_at`. Used by the **one-active-game** guard (§9) so conflicts can include the external `gameGuid` needed to rejoin. Returns `null` only when the player has no non-terminal game. Internal `int` IDs from the returned entity are never serialized.
  - `Task<int> MarkLeftAsync(int gameId, int playerId, DateTime leftAt, CancellationToken)` — sets `left_at` for explicit leave; does NOT delete the row or release one-active-game eligibility.
  - `Task<int> SetConnectionAsync(int gameId, int playerId, bool connected, DateTime atUtc, CancellationToken)`.
  - `Task<int> UpdateAggregatesAsync(int participantId, int totalScore, short rw, short rl, short rd, MatchResults result, CancellationToken)` — set on game completion.
  - `Task<IReadOnlyList<GameParticipantEntity>> GetForGameAsync(int gameId, CancellationToken)`.
- `IRoundRepository`
  - `Task<RoundEntity> CreateAsync(int gameId, short roundNumber, DateTime startedAt, DateTime deadlineAt, CancellationToken)`.
  - `Task<RoundEntity?> GetCurrentAsync(int gameId, CancellationToken)` — highest `round_number` for the game.
  - `Task<IReadOnlyList<RoundEntity>> GetExpiredActiveRoundsAsync(DateTime nowUtc, CancellationToken)` — `WHERE state = WaitingForMoves AND deadline_at <= nowUtc`.
  - `Task<int> SetStateAsync(int roundId, RoundState newState, DateTime? resolvedAt, bool isDraw, CancellationToken)`.
- `IRoundMoveRepository`
  - `Task<RoundMoveEntity> SubmitAsync(int roundId, int playerId, Move move, DateTime submittedAt, CancellationToken)` — INSERT; conflict on `(round_id, player_id)` → caller maps to `409`.
  - `Task<RoundMoveEntity> RecordNoMoveAsync(int roundId, int playerId, CancellationToken)` — INSERT with `move = NULL`, `points_earned = 0`, `round_result = Loss`. Used by the resolver for absentees / forfeits.
  - `Task<int> ScoreMoveAsync(int roundMoveId, short pointsEarned, RoundResults result, CancellationToken)` — UPDATE applied during resolution.
  - `Task<IReadOnlyList<RoundMoveEntity>> GetForRoundAsync(int roundId, CancellationToken)`.

### Leaderboard

- `ILeaderboardRepository`
  - `Task<IReadOnlyList<LeaderboardEntryDto>> GetTopAsync(GameMode mode, int top, CancellationToken)` — reads `vw_leaderboard`.
  - `Task<IReadOnlyList<ScoreboardMatchDto>> GetScoreboardAsync(GameMode mode, int top, CancellationToken)` — reads the latest completed matches for the mode after the latest `leaderboard_resets.reset_at`; default caller limit is 10.
  - `Task<int> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, int pointsDelta, CancellationToken)` — `INSERT … ON CONFLICT (player_id, game_mode) WHERE is_active DO UPDATE`.
  - `Task<int> ResetModeAsync(GameMode mode, CancellationToken)` — bulk `UPDATE … SET is_active = false`.
- `ILeaderboardResetRepository`
  - `Task<LeaderboardResetEntity> CreateAsync(GameMode mode, int byUserId, string? reason, CancellationToken)`.

### Scoreboard

The scoreboard is a recent-results view over completed games, not a new aggregate table.

| Contract | Decision |
|----------|----------|
| Grain | One row per completed match/game, not one row per round. |
| Scope | Mode-specific, matching the existing leaderboard tabs: `Pve`, `Pvp`, `PvpMultiplayer`. |
| Count | Return the 10 most recent completed matches for the selected mode. |
| Reset behavior | Reuse `POST /v2/leaderboard/reset`. The existing reset writes `leaderboard_resets(game_mode, reset_at, reason, reset_by_user_id)`; scoreboard queries only show games with `completed_at` after the latest reset timestamp for that mode. |
| Storage | No new table is required unless later product requirements ask for immutable scoreboard seasons independent from leaderboard reset history. |
| Participants | Include all participants in seat order, including COMPUTER for PVE, with GUID/display name/username, final score, and match result. |
| Security | Same as leaderboard read: `rpsls-user` required. Reset remains `rpsls-admin`. |

---

## 5. Application services (Phase S)

### `IUserSyncService` → `UserSyncService`

Resolves the JWT `sub` claim into a synced `UserEntity` on every authenticated request.

```csharp
Task<UserEntity> SyncCurrentUserAsync(CancellationToken cancellationToken);
```

Behavior:

1. Read `sub` (parsed as `Guid`), `preferred_username`, `email` from the current `ClaimsPrincipal` (via `ICurrentUser`). **Important:** `JwtBearerOptions.MapInboundClaims` is set to `false` in `AddKeycloakAuthentication` so that all claim names on the principal match their raw JWT names — without this, .NET remaps `"sub"` to `ClaimTypes.NameIdentifier` and `FindFirstValue("sub")` returns `null`. See [ADR-0012](../docs/adr/ADR-0012-map-inbound-claims-false.md).
2. `IUserRepository.GetByExternalIdAsync(sub)`:
   - **Hit:** if `username` / `email` differ from the JWT, write through (`UpsertAsync`); return the row.
   - **Miss:** call `IKeycloakAdminClient.GetUserAsync(sub)` to fetch authoritative profile (display name, attributes), `UpsertAsync`, return.
3. **Gating:** if `is_banned` → throw `ForbiddenException("user_banned")`. If `is_inactive` → throw `ForbiddenException("user_inactive")`. These are caught by `GlobalErrorHandler` → `403`.
4. The synced entity is cached **per request** (scoped DI) so downstream services don't re-query.

`IKeycloakAdminClient` (under `Abstractions/External/`) wraps the Keycloak Admin REST API using a service-account token. Implementation in `RPSSL.Application/External/KeycloakAdminClient.cs` using typed `HttpClient` (same `AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>` pattern as `DistributedRandomProvider`). HTTP calls are made directly on the injected `HttpClient`; `IHttpApiClient` is not used here. Credentials come from `KeycloakConfiguration` (extend the existing class with `AdminClientId`, `AdminClientSecret`, `AdminBaseUrl`).

The `rpsls-api-admin` Keycloak client must have its service account granted the **`view-users`** role from the `realm-management` client — without it the Admin REST API returns `403 Forbidden`. This is configured in `Docker/keycloak/realms/rpsls-realm.json` as a `service-account-rpsls-api-admin` user entry with `"clientRoles": { "realm-management": ["view-users"] }`. `GetUserAsync` treats both `404` and `403` as `null` so user sync falls back to JWT claims rather than throwing — but the role must be present for authoritative profile data to be fetched on first sight.

> **Cost note:** the Admin API call only happens on **first sight** of a user. Steady state is one cheap `SELECT` per request. `username` / `email` are sourced from the JWT, not Keycloak, on subsequent requests.

### `IPlayerProfileService` → `PlayerProfileService`

- `Task<PlayerEntity> EnsureProfileAsync(int userId, string? displayName, CancellationToken)` — used by `PATCH /v2/players/me/profile` and all gameplay entry points; idempotent (returns existing profile if one exists). When creating a new profile, seeds `display_name` from the `displayName` argument — callers pass `currentUser.Username` so the player starts with a recognisable name without an extra step.
- `Task GuardPlayableAsync(int playerId, CancellationToken)` — invoked by backend start/join flows before any new participation is created. It loads the profile by internal player id, checks `is_inactive`, `is_suspended` + `suspended_until`, and lazily clears `is_suspended` if `suspended_until <= now`. When the suspension is still active, throw a structured `PlayerSuspendedException` (or equivalent `ForbiddenException` detail type) that maps to `403` with `error = "player_suspended"` and `suspendedUntil`. UI code must consume this backend response rather than maintaining local suspension state.

### `IGameOrchestrator` → `GameOrchestrator`

The **mode-agnostic** facade for the v2 endpoints. Owns the lobby/round/game state machine. Composes the repositories, `IGamePersistenceService`, `IGameNotifier`, and `IGameClock`.

```csharp
Task<GameEntity> StartGameAsync(int initiatorPlayerId, GameMode mode, short expectedPlayers, CancellationToken);
Task<GameEntity> JoinAsync(Guid joinToken, int joinerPlayerId, CancellationToken);
Task LeaveLobbyAsync(int gameId, int playerId, CancellationToken);
Task<RoundEntity> SubmitMoveAsync(int gameId, short roundNumber, int playerId, Move move, CancellationToken);
Task ResolveExpiredRoundAsync(int roundId, CancellationToken);
Task ExpireLobbyAsync(int gameId, CancellationToken);
Task HandleParticipantConnectionAsync(int gameId, int playerId, bool connected, CancellationToken);
```

Key responsibilities:

- **Active-game uniqueness check** at `StartGameAsync` and `JoinAsync` (§9). If the player already has a pending/active game, throw a structured conflict carrying `ActiveGameDto` so the UI can offer a resume/rejoin action without first calling `/v2/users/me`.
- **Backend-owned playable guard** before start/join: `GameFacadeService` resolves the current player and calls `GuardPlayableAsync` before `StartGameAsync`, `StartPvpAsync`, `StartMultiplayerAsync`, or `JoinAsync` can create participation. Suspended players receive `403 player_suspended`; the orchestrator is never called for those requests.
- **Lobby auto-start** at `JoinAsync`: when seat count reaches `expected_players`, transactionally flip the game `Pending → Active` and call `StartFirstRoundAsync` (private).
- **Round lifecycle**: create round, set `deadline_at = now + 10s`, broadcast `RoundStarted`, accept moves, fire resolve when all moves in OR deadline reached.
- **Mass-disconnect detection** at the **start of every round**: count `is_connected = false` participants; if `disconnected*2 > totalSeats` → abort with `MassDisconnect` (per [GAMEPLAY_PLAN §6](./GAMEPLAY_PLAN.md)).
- **Game completion** when `roundNumber == total_rounds` resolves: compute per-player `MatchResults`, `IGamePersistenceService.CompleteGameAsync(...)`, broadcast `GameCompleted`.

**SignalR notification contract** — the following notification sequence is mandatory:

- **`SubmitMoveAsync`**: after `IRoundMoveRepository.SubmitAsync` succeeds, (1) send `MoveAcknowledged` to the **individual connection** (`connectionId` passed as a new parameter — see below); (2) if all seats have now submitted, call `IGamePersistenceService.ResolveRoundAsync`; (3) send `RoundResolved` to the group; (4) if `roundNumber == total_rounds`, call `CompleteGameAsync` + send `GameCompleted`; else call `AdvanceToNextRoundAsync` + send `RoundStarted` for round N+1.
- **`ResolveExpiredRoundAsync`** (timer sweeper path): after `ResolveRoundAsync`, (1) send `RoundResolved` to the group; (2) branch to `GameCompleted` or `RoundStarted` as above. The sweeper does **not** send `MoveAcknowledged` (there is no individual connection to target).
- **`connectionId` threading**: add `string connectionId` as a parameter to `SubmitMoveAsync` in `IGameOrchestrator`. The hub supplies `Context.ConnectionId` at the call site.

### `IGamePersistenceService` → `GamePersistenceService`

Pure persistence + scoring; no realtime, no scheduling. Wraps `MoveProcessingEngine` + `RoundScoringEngine`. Single transaction per call.

```csharp
Task<RoundResolutionDto> ResolveRoundAsync(int gameId, int roundId, CancellationToken);
Task<GameCompletionDto> CompleteGameAsync(int gameId, CancellationToken);
Task AbortGameAsync(int gameId, AbortReason reason, CancellationToken);
```

`ResolveRoundAsync`:

1. `BEGIN; SELECT … FOR UPDATE` on the `games` row to serialize round resolution.
2. Load the round and its existing `round_moves`.
3. For each connected, non-left participant **without** a row, call `IRoundMoveRepository.RecordNoMoveAsync`. If `gameMode = Pve` and the COMPUTER seat has no row, draw via `IRandomChoiceProvider` and submit it now.
4. Run `MoveProcessingEngine.PlayRound` → `RoundScoringEngine.ScoreRoundResults`. Because `MoveProcessingEngine` uses `Guid` player IDs and the database uses `int`, call `IGameRepository.GetPlayersForGameAsync(gameId)` to build an `int → Guid` map before constructing `PlayerMove` objects. After scoring, map `Guid` results back to `int` for `ScoreMoveAsync`.
5. `ScoreMoveAsync` for every move row; update `rounds.state = Resolved`, `is_draw`, `resolved_at`.
6. Apply per-player deltas to `game_participants.total_score`, `rounds_won/lost/drawn`.
7. `COMMIT`.

`CompleteGameAsync`:

1. Compute final `match_result` per participant from accumulated scores (gameplay plan §3.4).
2. Set `games.status = Completed`, `completed_at`, `is_draw`.
3. Update each `game_participants.match_result`.
4. For every **human** participant: `IPlayerStatsRepository.UpsertAfterGameAsync` + `ILeaderboardRepository.UpsertAfterGameAsync`. COMPUTER (`players.id = 1`) is skipped at both.

`AbortGameAsync`:

1. Set `games.status = Aborted`, `abort_reason`.
2. **Default-loss writes** (only when reason ∈ `{LobbyTimeout, MassDisconnect, PlayerAbandoned}`): for every human participant in the non-terminal game, write a `Loss` to **both** `player_stats` and `leaderboard` with `pointsDelta = 0`. COMPUTER skipped. `left_at` is presence state, not release from the game or stats eligibility. Reasons `HostLeft` and `Admin` write **no** stats — see GAMEPLAY_PLAN §6.

### `IGameClock`

Trivial abstraction over `DateTime.UtcNow`. Lets tests inject deterministic time. One implementation: `SystemGameClock`.

### `IGameNotifier` → `SignalRGameNotifier`

Adapter over `IHubContext<GameHub>`. Methods mirror the event table in §6. Lives in `RPSSL.Api/Hubs/SignalRGameNotifier.cs` and is the **only** caller of `IHubContext` outside the hub itself, so service code stays free of `Microsoft.AspNetCore.SignalR` references.

The interface has **eight** methods. Seven target the group (`Clients.Group($"game:{gameGuid}")`): `LobbyUpdatedAsync`, `GameStartedAsync`, `RoundStartedAsync`, `RoundResolvedAsync`, `ParticipantConnectionChangedAsync`, `GameCompletedAsync`, `GameAbortedAsync`. The eighth — `MoveAcknowledgedAsync(string connectionId, MoveAcknowledgedDto dto, CancellationToken)` — targets the **individual connection** (`Clients.Client(connectionId)`) only. `NullGameNotifier` provides no-op implementations for all eight.

---

## 6. SignalR — `GameHub` (Phase H)

Path: `/hubs/game`. Authorization: `[Authorize(Policy = RpsslPolicies.RequireUser)]`. Wired in `Program.cs` via `app.MapHub<GameHub>("/hubs/game")`.

### Hub methods (client → server)

| Method | Behavior |
|---|---|
| `JoinGameGroup(Guid gameGuid)` | Resolves the player and verifies they are already a participant of that non-terminal game. It never creates a brand-new participant; first-time lobby joins must use `POST /v2/games/join/{joinToken}`. If an existing participant previously left, rejoining clears/supersedes `left_at`, adds the connection to SignalR group `game:{gameGuid}`, calls `IGameOrchestrator.HandleParticipantConnectionAsync(gameId, playerId, connected: true)`, and returns a **full `GameStateDto`-compatible snapshot** — the same shape as REST `GET /v2/games/{guid}/state` — by calling `IGameFacadeService.GetStateAsync` internally. The slim 3-field `GameSnapshotDto` is insufficient and must not be returned. |
| `LeaveGameGroup(Guid gameGuid)` | Removes from group; flips connection state. Does NOT mark `left_at` (that's `POST /v2/games/{guid}/leave`). |

### Hub lifecycle

`OnDisconnectedAsync`:

1. For every game group the connection was in, look up the participant and call `HandleParticipantConnectionAsync(gameId, playerId, connected: false)`.
2. The orchestrator updates `is_connected = false`, `disconnected_at = now`, broadcasts `ParticipantConnectionChanged`. Disconnects do not abort the game by themselves — round resolution and the mass-disconnect rule handle the consequences.

### Server → client events

These are emitted by `SignalRGameNotifier`. Group is always `game:{guid}` unless noted.

| Event | Payload | Sent when |
|---|---|---|
| `LobbyState` | `LobbyStateDto { participants[], expectedPlayers, lobbyDeadline }` | Any join / leave on a `Pending` game |
| `GameStarted` | `GameStartedDto { gameGuid, mode, participants[], totalRounds, firstRound }` | `Pending → Active` transition |
| `RoundStarted` | `RoundStartedDto { roundNumber, deadlineAt, connectedPlayerGuids[] }` | New round begins |
| `RoundResolved` | `RoundResolvedDto { roundNumber, isDraw, moves: PlayerMoveResultDto[], scores: RoundScoreDto[], resolvedAtUtc }` | Round transitions to `Resolved` |
| `MoveAcknowledged` | `MoveAcknowledgedDto { roundNumber }` | Individual connection only — after server records the move |
| `ParticipantConnectionChanged` | `{ playerGuid, connected }` | Hub `OnConnectedAsync` / `OnDisconnectedAsync` for a known participant |
| `GameCompleted` | `GameCompletedDto { outcomes: PlayerOutcomeDto[], isDraw }` | Final round resolved |
| `GameAborted` | `GameAbortedDto { reason, statsImpact }` | Lobby timeout, mass disconnect, host left, admin |

### Hub DTO shapes (corrected)

The canonical shapes for hub event payloads. These are the source of truth for both `RPSSL.Infrastructure/Models/Hub/HubDtos.cs` and the UI `events.ts` type definitions.

**`ParticipantDto`** (used in `LobbyStateDto` and `GameStartedDto`):

| Field | Type | Notes |
|---|---|---|
| `playerGuid` | `Guid` | External-facing GUID only |
| `displayName` | `string` | Renamed from `Username` |
| `seat` | `short` | |
| `isConnected` | `bool` | |
| `totalScore` | `int` | Cumulative game score |
| `roundsWon` | `short` | |
| `roundsLost` | `short` | |
| `roundsDrawn` | `short` | |
| `matchResult` | `MatchResult` | `"Pending"` while game is active |

**`PlayerMoveResultDto`** (inside `RoundResolvedDto.moves`):

| Field | Type | Notes |
|---|---|---|
| `playerGuid` | `Guid` | |
| `displayName` | `string` | Added for UI display; resolved from participant list |
| `move` | `Move?` | Null if player submitted no move |
| `pointsEarned` | `short` | |
| `roundResult` | `RoundResults` | Renamed from `result` |

**`RoundScoreDto`** (inside `RoundResolvedDto.scores`):

| Field | Type | Notes |
|---|---|---|
| `playerGuid` | `Guid` | |
| `cumulativeScore` | `int` | Cumulative after this round |

**`RoundResolvedDto`**:

| Field | Type | Notes |
|---|---|---|
| `roundNumber` | `short` | |
| `isDraw` | `bool` | |
| `moves` | `IReadOnlyList<PlayerMoveResultDto>` | |
| `scores` | `IReadOnlyList<RoundScoreDto>` | Replaces `cumulativeScores: Dictionary<Guid, int>` |
| `resolvedAtUtc` | `DateTime` | UTC timestamp of resolution |

**`PlayerOutcomeDto`** (inside `GameCompletedDto.outcomes`):

| Field | Type | Notes |
|---|---|---|
| `playerGuid` | `Guid` | Must be the actual player GUID — not `Guid.Empty` |
| `result` | `MatchResults` | `"Win"` / `"Loss"` / `"Draw"` |
| `totalScore` | `int` | Final game score |

The SignalR transport supplements — does not replace — REST. Clients can always `GET /v2/games/{guid}/state` to recover full state on reconnect (§7.2).

---

## 7. v2 API endpoints (Phase A)

All endpoints below are under `/v2` and require authentication. Authorization defaults to `RpsslPolicies.RequireUser` unless explicitly noted as admin (`RequireAdmin`). Bodies and responses are documented as DTO names; concrete shapes live in `RPSSL.Infrastructure/Models/`.

### 7.1 Identity & profile

| Verb / Path | Auth | Body | Returns | Notes |
|---|---|---|---|---|
| `GET /v2/users/me` | User | — | `MeDto { user, player?, activeGame? }` | Triggers `UserSyncService`. Returns 200 with the bare `user` even if no `player` profile exists. `activeGame` populated from `IGameRepository.GetActiveOrPendingForPlayerAsync`. |
| `PATCH /v2/players/me/profile` | User | `{ "displayName": "string?" }` | `PlayerDto` | Idempotent upsert — creates a player profile if none exists (seeding `display_name` from JWT `preferred_username`), or updates `display_name` if one already exists. `displayName` is optional (null accepted). |
| `POST /v2/players/me/deactivate` | User | — | `204` | Sets `players.is_inactive = true`. |
| `POST /v2/players/me/reactivate` | User | — | `204` | |
| `POST /v2/users/me/deactivate` | User | — | `204` | Sets `users.is_inactive = true`. *Token revocation is out of scope.* |
| `POST /v2/users/me/reactivate` | User | — | `204` | |

### 7.2 Game lifecycle

| Verb / Path | Auth | Body | Returns | Notes |
|---|---|---|---|---|
| `POST /v2/games/pve` | User | — | `GameDto { gameGuid, mode, status=Active, totalRounds, joinToken=null, lobbyDeadline=null, startedAt }` | Creates `games(mode=Pve, status=Active, expected_players=2, lobby_deadline=NULL, join_token=NULL)`, seats `[(me,1),(COMPUTER,2)]`, creates round 1 immediately. Backend first checks suspension and active-game eligibility. `403 player_suspended` blocks creation; `409 active_game_exists` includes `activeGame` so the UI can rejoin. Fetch `GET /v2/games/{gameGuid}/state` or `JoinGameGroup` for `currentRound`. |
| `POST /v2/games/pvp` | User | — | `LobbyDto { gameGuid, joinToken, joinUrl, lobbyDeadline }` | Creates `games(mode=Pvp, status=Pending, expected_players=2, lobby_deadline=now+2min)`, seat 1 = me. `joinToken` is the canonical share token; browser-share URLs use the UI route `/play/join/{joinToken}`. Same backend-owned `403 player_suspended` and `409 active_game_exists` behavior as PVE. |
| `POST /v2/games/multiplayer` | User | `CreateMultiplayerRequest { expectedPlayers: 3..9 }` | `LobbyDto` | Creates `games(mode=PvpMultiplayer, status=Pending, expected_players, lobby_deadline=now+2min)`, seat 1 = me. `joinToken` is the canonical share token; browser-share URLs use the UI route `/play/join/{joinToken}`. Same backend-owned `403 player_suspended` and `409 active_game_exists` behavior as PVE. |
| `POST /v2/games/join/{joinToken}` | User | — | `GameDto` or `LobbyDto` | API join action used by the frontend `/play/join/{joinToken}` route. Validates: player is playable, status=Pending, deadline not passed, joiner ≠ initiator, no other active/pending game except this same game when rejoining, lobby not full. `403 player_suspended` prevents joining. `409 active_game_exists` includes `activeGame` for resume when the conflict is another game. Auto-starts the game when the join fills the final seat (response is `GameDto` in that case, `LobbyDto` otherwise). |
| `POST /v2/games/{gameGuid}/leave` | User | — | `204` | Explicit leave only. Marks `left_at` and `is_connected=false`, but does not release the one-active-game constraint; the participant may rejoin the same non-terminal game and may not start/join another game until this game is `Completed` or `Aborted`. While `Pending`, broadcasts `LobbyState`; while `Active`, future missed rounds are forfeits for this player. Browser refresh and hub disconnect must not call this endpoint. |
| `POST /v2/games/{gameGuid}/rounds/{n}/move` | User | `SubmitMoveRequest { move }` | `204` | First-write-wins (§9.3). `409` on resubmit, deadline passed, wrong round, or not a participant. |
| `GET /v2/games/{gameGuid}/state` | User | — | `GameStateDto` | Current reconnect snapshot: participants + connection state, current round + deadline, cumulative scores, join metadata for pending games. |

### 7.3 Leaderboard & admin

| Verb / Path | Auth | Body | Returns | Notes |
|---|---|---|---|---|
| `GET /v2/leaderboard/{mode}/{top?}` | User | — | `IReadOnlyList<LeaderboardEntryResponseDto>` | Reads `vw_leaderboard`; default `top=10`, capped at `100`. Route segments (not query params) per API reference. |
| `GET /v2/leaderboard/{mode}/scoreboard` | User | — | `IReadOnlyList<ScoreboardMatchResponseDto>` | Returns the 10 latest completed matches for the selected mode after the latest reset timestamp. |
| `POST /v2/leaderboard/reset` | Admin | `ResetLeaderboardRequest { gameMode, reason? }` | `204` | Records `reset_by_user_id` from JWT, deactivates aggregate leaderboard rows for that mode, and establishes the scoreboard cutoff for that mode. |
| `POST /v2/admin/users/{userGuid}/ban` | Admin | `BanRequest { reason }` | `204` | |
| `POST /v2/admin/users/{userGuid}/unban` | Admin | — | `204` | |
| `POST /v2/admin/players/{playerGuid}/suspend` | Admin | `SuspendRequest { suspendedUntil, reason }` | `204` | |
| `POST /v2/admin/players/{playerGuid}/unsuspend` | Admin | — | `204` | |

### 7.4 Endpoint contract conventions

- All bodies validated via existing FluentValidation pipeline (`IBaseValidatedRequest` marker).
- Errors use the existing `GlobalErrorHandler` mapping.
  - Generic conflicts use `ConflictException` → `409` with `{ error: "code", message: "..." }`.
  - Active-game conflicts use `error: "active_game_exists"` and add `activeGame: ActiveGameDto` to the same 409 body. This is the authoritative rejoin payload for the UI.
  - Active suspensions use `403` with `{ error: "player_suspended", message: "...", suspendedUntil: "..." }`. Start and join endpoints must return this before creating any game, lobby seat, round, or SignalR group membership side effect.
- Mode names accepted as strings (`"Pve"`, `"Pvp"`, `"PvpMultiplayer"`) via `JsonStringEnumConverter`.
- All GUIDs are externally-visible IDs; internal `int` IDs never appear in responses.

---

## 8. Background services — timer sweeper (Phase T)

A single hosted service drives both timers. It lives in `RPSSL.Api/HostedServices/GameTimerSweeperService.cs` and is registered via `services.AddHostedService<GameTimerSweeperService>()`.

```text
loop forever:
    every 1 second (PeriodicTimer):
        nowUtc = clock.UtcNow

        # Round resolution
        expiredRounds = roundRepo.GetExpiredActiveRoundsAsync(nowUtc)
        for r in expiredRounds (parallel, bounded to 8):
            try: orchestrator.ResolveExpiredRoundAsync(r.Id)
            catch: log + continue

        # Lobby expiry
        expiredLobbies = gameRepo.GetExpiredLobbiesAsync(nowUtc)
        for g in expiredLobbies (parallel, bounded to 8):
            try: orchestrator.ExpireLobbyAsync(g.Id)
            catch: log + continue
```

Properties:

- **Crash-safe by design** — any timer it missed during downtime is picked up on the next tick after restart, because the predicates query `deadline_at <= now()`.
- **Idempotent** — orchestrator methods short-circuit if the round is already `Resolved` or the game is no longer `Pending`. The sweeper's only contract is "fire eventually within ~1s of the deadline".
- **No per-game timers / dictionaries to maintain** — survives restart with zero in-memory state.
- **Bounded parallelism** — `Parallel.ForEachAsync` with `MaxDegreeOfParallelism = 8` so a flood of expirations doesn't overwhelm the DB pool.

The 1-second tick is a deliberate trade: round timers can fire up to 1s late, but in exchange we get a near-zero-bug, restart-tolerant scheduler. Tighter precision is not needed for a 10-second round.

---

## 9. Concurrency & ordering

### 9.1 Active-game uniqueness (one-active-game rule)

Per [GAMEPLAY_PLAN §1](./GAMEPLAY_PLAN.md), a player cannot start or join a game while they have any non-terminal participation. Postgres index predicates can't reference other tables, so this is enforced at the application layer with an advisory lock to make it race-safe.

Inside `StartGameAsync` and `JoinAsync`:

```sql
BEGIN;
SELECT pg_advisory_xact_lock(@playerId);

SELECT g.*
FROM   game_participants gp
JOIN   games g ON g.id = gp.game_id
WHERE  gp.player_id = @playerId
  AND  g.status IN (1, 2);

INSERT INTO games (...) RETURNING id;
INSERT INTO game_participants (...);
COMMIT;
```

If the active-game query returns a row, map the `GameEntity` to `ActiveGameDto` and throw an active-game conflict that serializes as:

```json
{
  "error": "active_game_exists",
  "message": "Player already has an active or pending game.",
  "activeGame": {
    "gameGuid": "018e...",
    "mode": "Pve",
    "status": "Active",
    "totalRounds": 5,
    "startedAt": "2026-04-24T12:00:00Z"
  }
}
```

The query intentionally does **not** filter on `gp.left_at`: explicit leave is presence state, not release from a non-terminal game. A player who has left may rejoin the same game until it becomes `Completed` or `Aborted`, but may not start or join another game in the meantime.

The advisory lock is per-player and held only for the duration of the transaction. The UI must not call `/v2/users/me` to discover this state before creating or joining; it should attempt the action and react to the backend's structured error.

### 9.2 Round resolution

Only the orchestrator (via `IGamePersistenceService.ResolveRoundAsync`) writes to `rounds.state` and `round_moves.points_earned`. The transaction takes a `SELECT … FOR UPDATE` on the `games` row at entry, so the timer sweeper and the "all moves submitted" path can't both resolve the same round.

### 9.3 Move submission

Conflict on `(round_id, player_id)` unique constraint enforces "first submission wins". The handler catches `PostgresException { SqlState: "23505" }` and translates to `ConflictException("move_already_submitted")` → `409`.

After every successful submission, the orchestrator checks "are all expected moves in?" and, if so, calls `ResolveRoundAsync` immediately. The timer sweeper only fires for rounds where the deadline elapsed first.

### 9.4 Lobby auto-start

The "is the lobby full?" check + transition is wrapped in the same advisory-locked transaction as the `JoinAsync` insert, so two simultaneous joins racing for the final seat can't both think they completed the lobby.

---

## 10. Phase plan

Phases are layered for parallel work but each depends on the prior one's interfaces being merged.

| Phase | Deliverable | Depends on |
|---|---|---|
| **R** — Repositories | All `IXxxRepository` interfaces + Dapper implementations (§4) | DB schema (already done) |
| **S** — Services | `UserSyncService`, `PlayerProfileService`, `GamePersistenceService`, `GameOrchestrator`, `GameClock` (§5) | R |
| **H** — SignalR Hub | `GameHub`, `SignalRGameNotifier`, `IGameNotifier` interface (§6) | S |
| **T** — Timer sweeper | `GameTimerSweeperService` hosted service (§8) | S |
| **A** — API endpoints | All v2 controllers (§7) | S, H, T |
| **V** — Verification | E2E walk-throughs (§11), test suite (§12) | A |

R, H, and T can be developed in parallel after their interfaces are merged. v1 is untouched throughout.

---

## 11. End-to-end walk-throughs (verification)

These mirror the sequences in [GAMEPLAY_PLAN §8](./GAMEPLAY_PLAN.md) but specify the concrete API + hub interactions.

### 11.1 Authenticated PVE, 5 rounds

```text
UI → GET /v2/users/me            (UserSync upsert, returns activeGame=null)
UI → POST /v2/games/pve          (returns GameDto; round 1 is created server-side)
UI → connect /hubs/game, JoinGameGroup(gameGuid)
   ← GameStateDto with currentRound=1
   ← RoundStarted(1, deadline)
UI → POST /v2/games/{g}/rounds/1/move {move:Rock}
     server: orchestrator immediately resolves (only one human seat to wait for)
            → IRandomChoiceProvider draws COMPUTER move
            → MoveProcessingEngine + RoundScoringEngine
            → persist
   ← RoundResolved(1, moves, points, cumulative)
   ← RoundStarted(2, deadline)
... rounds 2..5 ...
   ← GameCompleted(finalScores, outcome, leaderboardSnapshot)
     server: stats + leaderboard upsert (human only)
```

### 11.2 PVP with lobby auto-start

```text
A → POST /v2/games/pvp           → LobbyDto { joinToken, lobbyDeadline=+2m }
A → /hubs/game JoinGameGroup
B opens UI /play/join/{joinToken}
B → GET /v2/users/me
B → POST /v2/games/join/{joinToken}
     server: advisory-lock(B), uniqueness check, INSERT participant seat=2
            seats == expected_players → flip Active, create round 1
            broadcast GameStarted, RoundStarted
B → /hubs/game JoinGameGroup
   ← (both) GameStarted, RoundStarted(1)
... rounds proceed identically to PVE except both moves come from humans ...
```

### 11.3 PVP lobby timeout (default loss)

```text
A → POST /v2/games/pvp           → joinToken issued, lobby_deadline=t+2m
... 2 minutes pass, no joiner ...
sweeper tick (t+2m+ε): GetExpiredLobbiesAsync returns this game
                       → orchestrator.ExpireLobbyAsync
                       → AbortGameAsync(LobbyTimeout)
                       → for A (only joined player): stats+leaderboard losses++
   ← (A) GameAborted(LobbyTimeout, statsImpact)
```

### 11.4 Multiplayer mid-game disconnect, then reconnect

```text
Host + 4 join (5 total). Game starts, round 1 resolves normally.
Round 2 starts: player C's WebSocket drops.
   hub OnDisconnectedAsync → orchestrator.HandleParticipantConnectionAsync(false)
                          → game_participants.is_connected=false, disconnected_at=now
   ← (others) ParticipantConnectionChanged(C, connected=false)
Other 4 submit; orchestrator sees C is_connected=false → calls RecordNoMoveAsync(C)
   ← RoundResolved(2)
Round 3 starts: C still gone → orchestrator preempts at round-start, RecordNoMoveAsync(C).
Round 4 in flight: C reconnects → JoinGameGroup → clears/supersedes left_at if needed, is_connected=true (already past round start)
   ← (all) ParticipantConnectionChanged(C, connected=true)
   C cannot submit (round was created with C disconnected; moves table is locked at round start)
   ← RoundResolved(4) (C still gets the auto-loss for this round)
Round 5: C connected at round start, plays normally.
```

### 11.5 Multiplayer mass disconnect

```text
6-player game. After round 2, 4 players drop.
Round 3 about to start: orchestrator counts disconnected (4) > totalSeats/2 (3)
                       → AbortGameAsync(MassDisconnect)
                       → for all 6 human participants: stats+leaderboard losses++
   ← (all) GameAborted(MassDisconnect, statsImpact)
```

---

## 12. Testing strategy

### 12.1 Test design pattern (non-negotiable for all test projects)

All tests in `RPSSL.Application.Tests` and `RPSSL.Core.Tests` follow the **MockSetup builder pattern**:

- Each test class contains a private `MockSetup` class that holds all mock fields, initialized at declaration.
- Every dependency that needs a behavior configured uses `Mock<T>`. Dependencies that only need to exist (no behavior assertions) use `Mock.Of<T>()`.
- Behavior is configured via fluent builder methods that call `.Setup(...).Returns(...)` on the mock and return `this`.
- `GetInstance()` constructs the system under test, injecting `_mock.Object` for configured mocks and `Mock.Of<T>()` for unconfigured ones.
- Tests are **self-contained**: no `[TestInitialize]`, no class-level mutable state. Each test creates its own `MockSetup` inline.
- No `#region` blocks. No comments inside test classes. Test method names carry full intent in the form `Method_Scenario_ExpectedOutcome`.
- `TestContext TestContext { get; set; }` is declared at class level for `TestContext.CancellationToken` access where relevant.

```csharp
private class MockSetup
{
    private readonly Mock<IDependency> _dep = new();

    public MockSetup WithSomeBehavior(SomeValue v)
    {
        _dep.Setup(d => d.Method(v)).ReturnsAsync(someResult);
        return this;
    }

    public MyService GetInstance() =>
        new(_dep.Object, Mock.Of<ILogger<MyService>>());
}
```

See `DistributedRandomProviderTests`, `RandomChoiceProviderTests`, and `GameProviderTests` as canonical examples.

### 12.2 Repository integration tests

Repository tests run against a real PostgreSQL instance managed by **Testcontainers** (`Testcontainers.PostgreSql`). A shared `RepositoryIntegrationTestBase` starts the container once per assembly (`[AssemblyInitialize]`), applies the full DB schema from `scripts/sql_scripts/DB_INIT_PG.sql`, and exposes a static `IDbConnection` (backed by `NpgsqlConnection`).

Each test class:
- Inherits `RepositoryIntegrationTestBase`.
- Overrides setup with `[TestInitialize]` to truncate only its own table(s) via `CleanTablesAsync(...)`, ensuring a clean slate per test.
- Is decorated with **`[DoNotParallelize]`** so all repository test classes run sequentially. Without this, concurrent `TRUNCATE … RESTART IDENTITY CASCADE` calls across classes cause FK violations and spurious failures.

Exception paths (e.g., `ConflictException` from `PostgresException { SqlState: "23505" }`) are tested by submitting a duplicate row in the same test — no mocking needed since the real DB enforces the constraint.

`LeaderboardRepositoryTests` must cover `GetScoreboardAsync`: returns only `Completed` games for the requested mode, orders by `completed_at DESC`, caps at 10, excludes games completed at or before the latest reset timestamp for the mode, and groups participants in seat order without exposing internal integer IDs.

### 12.3 Application service unit tests

- `GameOrchestratorTests` — asserts state machine transitions, mass-disconnect math, lobby auto-start, default-loss writes, active-game-uniqueness rejection.
- `GamePersistenceServiceTests` — verifies COMPUTER seat skip, no-move row insertion, delta accumulation.
- `LeaderboardFacadeServiceTests` — maps repository scoreboard projections to response DTOs, preserves participant ordering, and delegates leaderboard reset through the existing reset service without adding a separate scoreboard reset path.
- `UserSyncServiceTests` — JIT path with mocked `IKeycloakAdminClient`.

All dependencies are mocked via `MockSetup`. `IGameClock` mock returns a pinned `DateTime`. `IGameNotifier` mock verifies specific events are dispatched with correct payloads.

### 12.4 Core unit tests

`RPSSL.Core.Tests` — `MoveProcessingEngineTests`, `RoundScoringEngineTests` already cover N-player scoring; add cases for **all-no-move** rounds (universal draw) and **mixed forfeit** rounds.

### 12.5 API integration tests

- `RPSSL.Api.Tests` — new `GameHubTests` using `WebApplicationFactory<Program>` + `HubConnectionBuilder`; spin up two test connections, exercise lobby join + round flow.
- `LeaderboardControllerTests` — add scoreboard route coverage: authenticated `GET /v2/leaderboard/{mode}/scoreboard` returns `200`, unauthenticated returns `401`, invalid/missing mode is non-OK, and the response contains no internal integer IDs.
- `LobbyTimeoutSweeperTests` — uses a fake `IGameClock` to advance time and asserts the sweeper aborts the lobby.
- **v1 regression gate:** run the existing `GameControllerTests` unchanged on every PR. Failure indicates accidental v1 modification.

### 12.3 Manual verification checklist

1. PVE happy path through `/v2/games/pve` (5 rounds → leaderboard updated).
2. PVP happy path: open two browsers, both authenticated, share frontend `/play/join/{joinToken}` URL, play through.
3. PVP lobby timeout: create lobby, wait 2 min, observe `GameAborted` and `losses++` on `/v2/users/me`.
4. Multiplayer auto-start when last seat fills (3-player lobby).
5. Multiplayer mid-game disconnect — refresh page, reconnect via `JoinGameGroup`, observe missed-rounds losses but no retroactive penalty.
6. Room refresh — refresh `/play/room/{gameGuid}` and verify no HTTP `POST /leave` occurs and `left_at` is not set.
7. Explicit leave and rejoin — leave through the UI confirmation, verify `left_at` is set, verify creating/joining a different game still returns `409 active_game_exists`, then rejoin the same non-terminal game.
8. Mass disconnect with a 4-player lobby: close 3 browsers, observe abort.
9. Active-game uniqueness: try `POST /v2/games/pve`, `POST /v2/games/pvp`, `POST /v2/games/multiplayer`, and `POST /v2/games/join/{joinToken}` while already in an active or pending game → `409 active_game_exists` with `activeGame.gameGuid` populated so the UI can resume/rejoin.
10. Admin ban: hit `/v2/users/{guid}/ban`, then any v2 endpoint as that user → `403`.
11. Active suspension gate: set `suspended_until = now()+60s`, then attempt `POST /v2/games/pve`, `POST /v2/games/pvp`, `POST /v2/games/multiplayer`, and `POST /v2/games/join/{joinToken}` → `403 player_suspended` with `suspendedUntil`; no game or participant row is created.
12. Suspension expiry: set `suspended_until = now()+5s`, attempt play after 6s → succeeds (lazy clear).

---

## 13. Configuration additions

Extend [`KeycloakConfiguration`](../rpssl-api/RPSSL/src/RPSSL.Api.AppConfiguration/Authentication/KeycloakConfiguration.cs):

```csharp
public string AdminClientId { get; set; } = string.Empty;
public string AdminClientSecret { get; set; } = string.Empty;
public string AdminBaseUrl { get; set; } = string.Empty;
```

**JWT claim mapping**: `JwtBearerOptions.MapInboundClaims = false` must be set so that raw JWT claim names (`"sub"`, `"preferred_username"`, `"email"`) are preserved on the `ClaimsPrincipal`. Without it, `"sub"` is silently renamed to `ClaimTypes.NameIdentifier` by the framework ([ADR-0012](../docs/adr/ADR-0012-map-inbound-claims-false.md)). Consequently, `CurrentUser.Email` reads `"email"` (raw) rather than `ClaimTypes.Email` (URN).

Add to `appsettings*.json`:

```json
"Keycloak": {
  "Authority": "...",
  "Audience": "...",
  "AdminClientId": "rpsls-api-admin",
  "AdminClientSecret": "...",
  "AdminBaseUrl": "http://localhost:8080"
},
"Game": {
  "LobbyTimeoutSeconds": 120,
  "RoundTimeoutSeconds": 10,
  "DefaultTotalRounds": 5,
  "TimerSweeperIntervalMs": 1000,
  "TimerSweeperParallelism": 8
}
```

`GameOptions` is registered via `services.Configure<GameOptions>(config.GetSection("Game"))` and consumed by `GameOrchestrator` and `GameTimerSweeperService` so the constants in this document never appear as magic numbers in code.

---

## 14. Bug fixes (Phase B)

These fixes were discovered during live testing after the initial phases shipped. They are tracked in [BACKEND_PLAN_TASKS.md Phase B](./BACKEND_PLAN_TASKS.md).

### B.1 JWT claim remapping (`MapInboundClaims = false`)

By default, the .NET `JwtBearer` middleware silently renames the `"sub"` claim to `ClaimTypes.NameIdentifier` before populating the `ClaimsPrincipal`. Because `CurrentUser.Sub` reads `"sub"` by raw name, the claim appeared missing at runtime.

**Fix**: Set `options.MapInboundClaims = false` on `JwtBearerOptions` in `RPSSL.Api.AppConfiguration/DependencyInjection.cs`. This preserves all JWT claim names as-is (`"sub"`, `"preferred_username"`, `"email"`). `CurrentUser.Email` must consequently read `"email"` (raw) rather than `ClaimTypes.Email` (URN). See [ADR-0012](../docs/adr/ADR-0012-map-inbound-claims-false.md).

### B.2 Concurrent connection sharing — `NpgsqlOperationInProgressException`

The original DI registration used `AddSingleton<IDbConnection, NpgsqlConnection>`, giving every repository and `PostgresAdvisoryLockService` the **same** physical connection. Npgsql connections are not thread-safe: only one command may be in progress at a time. At runtime, the `GameTimerSweeperService` held the singleton connection open (executing its round sweep `SELECT`) while a concurrent HTTP request's `UserSyncMiddleware` tried to use the same connection via `UserRepository.GetByExternalIdAsync` → Npgsql threw `NpgsqlOperationInProgressException`.

**Fix**: Register `NpgsqlDataSource` as a singleton (connection-pool owner) and `IDbConnection` as **scoped** via a factory:

```csharp
var dataSource = NpgsqlDataSource.Create(dbConfig.ConnectionString);
services.AddSingleton(dataSource);
services.AddScoped<IDbConnection>(_ =>
{
    var conn = dataSource.CreateConnection();
    conn.Open();
    return conn;
});
```

Each HTTP request scope and each sweeper tick scope (`scopeFactory.CreateAsyncScope()`) now gets its own pooled connection from `NpgsqlDataSource`, fully eliminating the concurrent-access exception. `BaseRepository<T>` and `PostgresAdvisoryLockService` continue to inject `IDbConnection` unchanged — they simply receive a fresh scoped connection rather than the old shared singleton.

### B.3 `users_pkey` PK collision — IDENTITY sequence desynced by seed rows

**Root cause**: The COMPUTER system user and player are seeded in `DB_INIT_PG.sql` with explicit `id = 1` using `OVERRIDING SYSTEM VALUE`. The `GENERATED BY DEFAULT AS IDENTITY` mechanism does **not** advance the underlying sequence when a value is explicitly provided — the sequence stays at `1`. The first real user registered via `UserRepository.UpsertAsync` (which omits `id` from the INSERT column list and relies on the sequence) receives `id = 1` from the sequence and collides with the COMPUTER row, producing:

```text
23505: duplicate key value violates unique constraint "users_pkey"
```

This error surfaces in `UserSyncMiddleware` → `UserSyncService.SyncCurrentUserAsync` → `UserRepository.UpsertAsync` on the first authenticated request after a fresh database volume.

**Fix**: Advance both sequences to `MAX(id)` immediately after the seed inserts in `DB_INIT_PG.sql`:

```sql
SELECT setval(pg_get_serial_sequence('users',   'id'), (SELECT MAX(id) FROM users));
SELECT setval(pg_get_serial_sequence('players', 'id'), (SELECT MAX(id) FROM players));
```

`setval` with the default `is_called = true` marks that value as already consumed; the next `nextval()` call returns `MAX(id) + 1`. On a live database that already has the desynced sequences, run the same two statements directly against the container without a volume wipe (see [DEVELOPER_GUIDE.md §9](./DEVELOPER_GUIDE.md)).

---

## 15. UI integration (Phase U — outside this doc's main scope)

`rpssl-ui/` work needed to consume the v2 surface:

- New `api/v2/` modules: `users.ts`, `players.ts`, `games.ts`, `leaderboard.ts`.
- New `signalr/gameClient.ts` wrapping `@microsoft/signalr` `HubConnectionBuilder` against `/hubs/game`, with auth token retrieval from the existing OIDC client.
- New pages: `LobbyPage`, `GameRoomPage`, `MultiplayerCreatePage`. Existing `PvePage` stays on `/v1/game/play` until product opts in to switching it to `/v2/games/pve`.
- Existing `LeaderboardsPage` switches to `/v2/leaderboard` (now requires auth, which UI already enforces via `RequireAuth`).

---

## 16. Out of scope (for this iteration)

- Spectator mode, rematch, tournaments, friends, chat (per [GAMEPLAY_PLAN §10](./GAMEPLAY_PLAN.md)).
- Token revocation on user self-deactivation (flag is set; downstream effects deferred).
- Multi-instance deployment — would require: SignalR Redis backplane, distributed lock service (Redis or Postgres-leased), distributed scheduler (Hangfire). Re-plan §6 / §8 / §9 if/when needed.
- Replacing `vw_leaderboard` with materialized view + scheduled refresh (currently fine as a regular view).
- GraphQL or gRPC surfaces.
- Anti-cheat measures beyond simultaneous-reveal (commit-reveal protocol etc.).

---

## 17. Open items (track separately)

These descend from [GAMEPLAY_PLAN §9](./GAMEPLAY_PLAN.md) and are NOT blocking for the phases above, but each will eventually need a one-paragraph spike:

1. **Reconnect window cap** — currently no upper bound. If a player stays disconnected for the entire game we don't kick them; the auto-loss-per-round + mass-disconnect rules absorb the consequences. Revisit if abuse appears.
2. **`maxRounds` configurability** — host-chosen 3 / 5 / 7. Schema already supports it (`games.total_rounds`); endpoint and validation work is small.
3. **PVE explicit abandon** — `POST /v2/games/{g}/abandon` for PVE so a player can give up and start fresh without waiting for round timeouts. Treats as `Aborted(PlayerAbandoned)` with default-loss writes.
4. **Lobby `leave` after deadline grace** — explicit leave remains presence state. Confirm whether the UI should offer any abandon/forfeit action that intentionally makes the game terminal.
