# Tasks: RPSLS Backend Implementation

> **Navigation**: [Index](INDEX.md) · [Backend Plan](BACKEND_PLAN.md) · [Architecture](ARCHITECTURE.md) · [Database](DATABASE.md) · [API Reference](api/API_REFERENCE.md)

## Instructions

This document is the **execution checklist** for the backend work specified in [BACKEND_PLAN.md](./BACKEND_PLAN.md). The plan is the authoritative source of truth for *what*, *why*, and *how it must behave*; this document is the authoritative source for *which discrete units of work remain* and *which have already shipped*. Read both before opening a PR — every task below maps 1:1 to one or more lines in the plan, and every task references the plan section that owns its rationale.

This checklist also depends on:
- [GAMEPLAY_PLAN.md](./GAMEPLAY_PLAN.md) — behavioral truth (timer values, scoring, abort semantics).
- [DB_SCHEMA_PLAN.md](./DB_SCHEMA_PLAN.md) — storage truth (column names, CHECK constraints).
- [DB_SCHEMA_TASKS.md](./DB_SCHEMA_TASKS.md) — schema task list (must be `[x]` before Phase R can finish).

### How to use this file

1. **Pick a task that is `[ ]` and whose dependencies are `[x]`.** Tasks are grouped by the **Phase plan** in [BACKEND_PLAN §10](./BACKEND_PLAN.md) (R → S → H → T → A → V). Within a phase, ordering is roughly dependency-first; explicit dependencies are called out inline.
2. **Read the corresponding section of `BACKEND_PLAN.md`** before writing code. Do not infer behavior from the task label alone — the plan carries the contract, the SQL fragments, the event payloads, and the cross-references you need.
3. **Mark the task `[x]` only when it is fully done**: code merged, file present at the documented path, public surface matches the plan, all referenced behaviors covered by tests (where the task lists tests), and the relevant verification step (§16) passes locally.
4. **Do not reorder, rename, or merge tasks** without updating the plan first. If a task turns out to be wrong, fix the plan, then update the task here in the same PR.
5. **Do not skip verification tasks.** The §16 walk-throughs are the contract that says "the backend actually behaves as designed".
6. **When every task is `[x]`, post a summary in chat** covering: (a) what was delivered, (b) any deviation from the plan with rationale, (c) any verification step waived and why, (d) follow-up items spawned by this work.

### Hard constraints (apply to every task — non-negotiable, see [BACKEND_PLAN §1](./BACKEND_PLAN.md))

- **No comments in code.** No `///` XML docs, no `//` line comments, no `/* */` blocks in C#. No `--` comments in SQL. Naming carries meaning. The plan documents intent in markdown; the code does not duplicate it.
- **Entities live exclusively in `RPSSL.Core/Entities/`** under `Common/`, `Users/`, `Players/`, `Games/`, `Leaderboard/`. Entities never appear in `Application` or `Infrastructure`.
- **Repository / service interfaces live exclusively in `RPSSL.Infrastructure/Abstractions/`** under the documented sub-folder (`Repositories/`, `Common/`, `External/`, `Game/`, `Players/`, `Users/`).
- **Implementations live in:** `RPSSL.Application/Services/` (domain services), `RPSSL.Application/Data/Database/Repositories/` (Dapper repos), `RPSSL.Application/External/` (HTTP clients), `RPSSL.Api/Hubs/` (SignalR), `RPSSL.Api/HostedServices/` (background services), `RPSSL.Api/Controllers/v2/` (v2 controllers). **Exception:** `CurrentUser`, `ApiUrlBuilder`, and `ConnectionRegistry` live in `RPSSL.Api/Infrastructure/` because they wrap ASP.NET Core concerns.
- **`KeycloakAdminClient`** uses typed `HttpClient` registered via `AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>`, identical pattern to `DistributedRandomProvider`. Do not use `IHttpApiClient`.
- **`MoveProcessingEngine` → DB bridging:** `GamePersistenceService` calls `IGameRepository.GetPlayersForGameAsync(gameId)` to get `PlayerEntity` list (with `Guid` and `int Id`), builds an `int → Guid` map, constructs `PlayerMove` objects for the engine, then maps Guid results back to `int` for persistence via `ScoreMoveAsync`.
- **Enums** in `RPSSL.Core/Enums/GameEnums.cs`, persisted as `smallint`. Always reference the enum at the call site, never an integer literal.
- **Exceptions** in `RPSSL.Core/Exceptions/`. New code uses `ConflictException` for `409`. All exceptions are mapped centrally by [`GlobalErrorHandler`](../rpssl-api/RPSSL/src/RPSSL.Api/Middlewares/GlobalErrorHandler.cs).
- **Single transaction** for any multi-table write that crosses the game/round boundary (round resolve, game completion, lobby abort, lobby auto-start, advisory-locked game start/join). The **service layer** owns the transaction; repositories are strictly single-table.
- **v1 is FROZEN.** `POST /v1/game/play`, `GET /v1/game/choices`, `GET /v1/game/choice` MUST NOT change behavior, contract, auth posture, or persistence. Verified by the existing `RPSSL.Api.Tests/GameControllerTests` regression gate. Mechanical refactors that preserve I/O exactly are allowed; nothing else.
- **Service code does not reference `Microsoft.AspNetCore.SignalR`.** All hub broadcasts go through `IGameNotifier`, whose only implementation lives in `RPSSL.Api/Hubs/`.
- **GUIDs only on the wire.** Internal `int` IDs never appear in DTOs, request bodies, response bodies, or hub payloads.
- **MockSetup builder pattern for all tests** *(plan §12.1)*. Every test class in `RPSSL.Application.Tests` and `RPSSL.Core.Tests` must contain a private `MockSetup` class with `Mock<T>` fields, fluent `WithX(...)` builder methods, and a `GetInstance()` factory. No `[TestInitialize]`, no class-level mutable state, no `#region` blocks, no inline comments. Exception: repository tests inherit `RepositoryIntegrationTestBase` and use `[TestInitialize]` for table truncation — this is deliberate. All repository test classes must carry `[DoNotParallelize]` *(plan §12.2)*.

### Conventions used in this checklist

- A task that touches an existing file is preferred over creating a new one.
- A task labeled "**(test)**" is a test-code deliverable; "**(verify)**" is a manual or scripted check, not a code change.
- A `[x]` here means the work is verified shipped on `main` against the current plan. If you discover otherwise, downgrade it to `[ ]` and add a note.
- Each task lists the plan section it implements in parentheses, e.g. *(plan §5.3)*.

---

## Phase I — Infrastructure (Compose / local dev)

These tasks are independent of any backend phase. Dependencies: none.

- [x] **I.1** Set `"sslRequired": "none"` in `Docker/keycloak/realms/rpsls-realm.json` so fresh volume imports do not require HTTPS. Root cause: OIDC discovery endpoint (`/.well-known/openid-configuration`) returns `403 HTTPS required` when `sslRequired` is `external` or `all` and the client connects over plain HTTP *(see [DEPLOYMENT.md §2](./DEPLOYMENT.md))*.
- [x] **I.2** Add `keycloak-config` one-shot service to `docker-compose.yml`. Depends on `keycloak: condition: service_healthy`. Runs `kcadm.sh update realms/rpsls -s sslRequired=none` to patch existing volumes where a prior import persisted `sslRequired=external`. `restart: "no"` so it exits cleanly after the single patch *(see [DEPLOYMENT.md §1](./DEPLOYMENT.md))*.
- [x] **I.3** Fix Keycloak healthcheck in `docker-compose.yml`: changed from `curl -f http://localhost:8080/health/ready` to `timeout 3 bash -c '</dev/tcp/localhost/9000'`. Reasons: (a) the Keycloak UBI9-minimal image ships without `curl`; (b) Keycloak 25+ serves `/health` on the **management port 9000**, not 8080 *(see [DEPLOYMENT.md §1](./DEPLOYMENT.md))*.\n- [x] **I.4** Fix CORS to support SignalR negotiate: replace wildcard `\"AllowedOrigins\": [\"*\"]` with explicit origins (`http://localhost:5173`, `http://localhost:3000`) in `appsettings.json` and `appsettings.Development.json`; add `.AllowCredentials()` to `ConfigureCors` in `RPSSL.Api/DependencyInjection.cs`. Root cause: `@microsoft/signalr` sends the negotiate POST with `credentials: 'include'`; browsers reject `Access-Control-Allow-Origin: *` for credentialed requests, so the wildcard origin blocked SignalR negotiation. ASP.NET Core forbids combining `AllowAnyOrigin()` with `AllowCredentials()`, so specific origins are required *(see [DEVELOPER_GUIDE.md §9](./DEVELOPER_GUIDE.md))*.\n\n---

---

## Phase R — Repositories

Depends on: [DB_SCHEMA_TASKS.md](./DB_SCHEMA_TASKS.md) tasks 1.x–14.x complete.

### R.1 Cross-cutting

- [x] **R.1.1** Add `ConflictException : DomainException` to `RPSSL.Core/Exceptions/` and wire `GlobalErrorHandler` to map it to HTTP `409` with body `{ error, message }` *(plan §1, §7.4)*.
- [x] **R.1.2** Confirm `BaseRepository<T>` SQL idioms are Postgres-correct (`RETURNING`, `gen_random_uuid()`, `@param`, no brackets) — depends on DB_SCHEMA_TASKS task 1.5 *(plan §4 preamble)*.
- [x] **R.1.3** Add a small `PostgresErrorMapper` helper in `RPSSL.Application/Data/Database/` that translates `PostgresException { SqlState: "23505" }` → `ConflictException(code)` so repositories don't repeat the catch *(plan §9.3)*.
- [x] **R.1.4 (test)** Add `[DoNotParallelize]` to every repository test class (`UserRepositoryTests`, `GameRepositoryTests`, `RoundMoveRepositoryTests`, `LeaderboardRepositoryTests`) to prevent concurrent `TRUNCATE … RESTART IDENTITY CASCADE` calls from causing FK violations *(plan 12.2)*.

### R.2 Users

- [x] **R.2.1** Define `IUserRepository` in `RPSSL.Infrastructure/Abstractions/Users/IUserRepository.cs` with the five methods listed in the plan *(plan §4 Users)*.
- [x] **R.2.2** Implement `UserRepository : BaseRepository<UserEntity>, IUserRepository` in `RPSSL.Application/Data/Database/Repositories/UserRepository.cs`.
- [x] **R.2.3** Implement `GetByExternalIdAsync` against the `ix_users_external_id` partial index *(plan §4)*.
- [x] **R.2.4** Implement `UpsertAsync` as `INSERT … ON CONFLICT (external_id) DO UPDATE SET username, email, updated_at RETURNING *` *(plan §4 Users)*.
- [x] **R.2.5** Implement `SetBanAsync` (writes `is_banned`, `ban_reason`, `banned_at`, `banned_by_user_id`) and `SetInactiveAsync` *(plan §4 Users)*.
- [x] **R.2.6** Register `IUserRepository → UserRepository` in `RPSSL.Application/DependencyInjection.cs` (scoped).

### R.3 Players

- [x] **R.3.1** Define `IPlayerRepository` in `RPSSL.Infrastructure/Abstractions/Players/IPlayerRepository.cs` with the five methods *(plan 4 Players)*. Updated: added `UpdateDisplayNameAsync(int id, string displayName, ct)` for the PATCH endpoint.
- [x] **R.3.2** Implement `PlayerRepository` in `RPSSL.Application/Data/Database/Repositories/`.
- [x] **R.3.3** Implement `CreateForUserAsync` honoring the `UNIQUE (user_id)` constraint; on `23505` raise `ConflictException("player_profile_exists")` *(plan 4)*.
- [x] **R.3.3a** Implement `UpdateDisplayNameAsync(int id, string displayName, ct)` — targeted `UPDATE players SET display_name = @DisplayName, updated_at = now() WHERE id = @Id RETURNING *`. Used exclusively by `UserFacadeService.UpdateDisplayNameAsync` via `PATCH /v2/players/me/profile`.
- [x] **R.3.4** Implement `SetSuspensionAsync` (writes `is_suspended`, `suspended_until`, `suspension_reason`, `suspended_by_user_id`) and `SetInactiveAsync`.
- [x] **R.3.5** Define `IPlayerStatsRepository` with `UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, CancellationToken)` in `Abstractions/Players/`.
- [x] **R.3.6** Implement `PlayerStatsRepository` using `INSERT … ON CONFLICT (player_id, game_mode) DO UPDATE SET total_wins = total_wins + @dw, total_losses = ..., total_draws = ..., games_played = games_played + 1, updated_at = now()` with the correct delta vector for `Win`/`Loss`/`Draw` *(plan §4 Players, §5 GamePersistenceService)*.
- [x] **R.3.7** Register both repositories in `DependencyInjection.cs`.

### R.4 Games / lobby / rounds

- [x] **R.4.1** Define `IGameRepository` in `Abstractions/Game/` with all methods listed in the plan *(plan §4 Games)*. Updated: removed multi-table `CreateAsync(entity, seats)` — each repo is single-table; added `GetByIdAsync(int id, ct)` for internal service use; removed `GetActiveOrPendingForPlayerAsync` (moved to participant repo); added `GetPlayersForGameAsync(int gameId, ct) → Task<IReadOnlyList<PlayerEntity>>` (JOIN `game_participants → players` ordered by `seat_number`, used by `GamePersistenceService` to bridge `int → Guid` for `MoveProcessingEngine`).
- [x] **R.4.2** Implement `GameRepository.CreateAsync` as a single-table insert into `games` only. The service layer (`IGameOrchestrator.StartGameAsync`) is responsible for wrapping `gameRepo.CreateAsync` + `participantRepo.AddAsync` calls in a transaction *(plan §4 Games, §1 single-transaction rule)*.
- [x] **R.4.3** Implement `GetByGuidAsync`, `GetByJoinTokenAsync` (uses `games.join_token` unique index).
- [x] **R.4.4** Implement `GameRepository.GetByIdAsync` — `SELECT * FROM games WHERE id = @Id LIMIT 1` (internal service use). The original id-only one-active-game guard moved to `IGameParticipantRepository.GetActiveGameIdForPlayerAsync`; B.4.1 supersedes it with a full active-game lookup for structured conflict responses.
- [x] **R.4.5** Implement `GetExpiredLobbiesAsync(nowUtc)` — `WHERE status = Pending AND lobby_deadline <= @now` (uses `ix_games_lobby_deadline`) *(plan §8)*.
- [x] **R.4.6** Implement `StartAsync` — single UPDATE flipping `status: Pending→Active`, setting `started_at`, clearing `lobby_deadline` and `join_token`. Returns affected row count.
- [x] **R.4.7** Implement `AbortAsync` — UPDATE setting `status = Aborted`, `abort_reason`, `completed_at = now()`.
- [x] **R.4.8** Implement `CompleteAsync` — UPDATE setting `status = Completed`, `is_draw`, `completed_at`.
- [x] **R.4.8a** Add `GetPlayersForGameAsync(int gameId, ct)` to `IGameRepository` and implement in `GameRepository` as `SELECT p.* FROM players p INNER JOIN game_participants gp ON gp.player_id = p.id WHERE gp.game_id = @gameId ORDER BY gp.seat_number` *(plan 4 Games, 5 GamePersistenceService int→Guid bridge)*.
- [x] **R.4.9** Define `IGameParticipantRepository` in `Abstractions/Game/` with all methods listed *(plan §4 Games)*. Includes `GetActiveGameIdForPlayerAsync(int playerId, ct) → Task<int?>` which backs the one-active-game guard (§9.1) — JOINs `games` for status filter, returns only `game_id`. Superseded by B.4.1 for structured active-game conflict responses.
- [x] **R.4.10** Implement `GameParticipantRepository.AddAsync` honoring `UNIQUE (game_id, player_id)` and `UNIQUE (game_id, seat_number)`; map `23505` to `ConflictException("seat_taken_or_already_joined")`.
- [x] **R.4.11** Implement `MarkLeftAsync` — sets `left_at`, does NOT delete the row (preserves audit + uniqueness).
- [x] **R.4.12** Implement `SetConnectionAsync` — sets `is_connected`, `disconnected_at` (NULL when reconnecting).
- [x] **R.4.13** Implement `UpdateAggregatesAsync` — single UPDATE of `total_score`, `rounds_won/lost/drawn`, `match_result`.
- [x] **R.4.14** Implement `GetForGameAsync` — `SELECT * FROM game_participants WHERE game_id = @id ORDER BY seat_number`.
- [x] **R.4.15** Define `IRoundRepository` in `Abstractions/Game/` with the four methods *(plan §4 Games)*.
- [x] **R.4.16** Implement `RoundRepository.CreateAsync` — INSERT with `state = WaitingForMoves`, `started_at`, `deadline_at`.
- [x] **R.4.17** Implement `GetCurrentAsync` — `ORDER BY round_number DESC LIMIT 1`.
- [x] **R.4.18** Implement `GetExpiredActiveRoundsAsync(nowUtc)` — `WHERE state = WaitingForMoves AND deadline_at <= @now` (uses `ix_rounds_active_deadline`) *(plan §8)*.
- [x] **R.4.19** Implement `SetStateAsync` — UPDATE `state`, optional `resolved_at`, `is_draw`.
- [x] **R.4.20** Define `IRoundMoveRepository` in `Abstractions/Game/` with the four methods *(plan §4 Games)*.
- [x] **R.4.21** Implement `RoundMoveRepository.SubmitAsync` — INSERT with `submitted_at`, default `points_earned = 0`, default `round_result = Loss`. On `23505` raise `ConflictException("move_already_submitted")` *(plan §9.3)*.
- [x] **R.4.22** Implement `RecordNoMoveAsync` — INSERT with `move = NULL`, `points_earned = 0`, `round_result = Loss`, `submitted_at = NULL` *(plan §5 GamePersistenceService)*.
- [x] **R.4.23** Implement `ScoreMoveAsync` — UPDATE `points_earned`, `round_result` for one row.
- [x] **R.4.24** Implement `GetForRoundAsync` — `SELECT * FROM round_moves WHERE round_id = @id`.
- [x] **R.4.25** Register all four game-domain repositories in `DependencyInjection.cs`.

### R.5 Leaderboard

- [x] **R.5.1** Define `ILeaderboardRepository` in `Abstractions/Game/` with the three methods *(plan §4 Leaderboard)*.
- [x] **R.5.2** Implement `LeaderboardRepository.GetTopAsync(GameMode, int top, ct)` — `SELECT … FROM vw_leaderboard WHERE game_mode = @m ORDER BY total_points DESC, total_wins DESC LIMIT @top`. `top` clamped 1..100 by caller.
- [x] **R.5.3** Implement `UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, int pointsDelta, ct)` — `INSERT … ON CONFLICT (player_id, game_mode) WHERE is_active DO UPDATE SET total_wins = total_wins + @dw, total_losses = ..., total_draws = ..., total_points = total_points + @dp, games_played = games_played + 1, updated_at = now()` matching the partial unique index *(plan §4, §5 GamePersistenceService)*.
- [x] **R.5.4** Implement `ResetModeAsync(GameMode, ct)` — `UPDATE leaderboard SET is_active = false, updated_at = now() WHERE game_mode = @m AND is_active = true`.
- [x] **R.5.5** Define `ILeaderboardResetRepository` and implement `LeaderboardResetRepository.CreateAsync(GameMode mode, int byUserId, string? reason, ct)` *(plan §4 Leaderboard)*.
- [x] **R.5.6** Register both repositories in `DependencyInjection.cs`.
- [x] **R.5.7** Add scoreboard projection records in the appropriate Core namespace: `ScoreboardMatchDto` and `ScoreboardParticipantDto` for repository/read-model use, plus response DTOs if separate wire records are preferred. They must expose GUIDs only, never internal IDs *(plan §4 Scoreboard)*.
- [x] **R.5.8** Extend `ILeaderboardRepository` with `GetScoreboardAsync(GameMode mode, int top, ct)`. Implementation reads completed games for the selected mode after the latest `leaderboard_resets.reset_at`, orders by `games.completed_at DESC`, limits to 10, and groups participants by seat *(plan §4 Scoreboard)*.
- [x] **R.5.9** Do not add a scoreboard reset table or endpoint. Reuse `leaderboard_resets` as the cutoff source written by the existing mode reset action *(plan §4 Scoreboard)*.

### R.6 Tests

- [x] **R.6.1 (test)** Write `UserRepositoryTests` against Testcontainers. Cover `UpsertAsync` insert path, update path (same `external_id` returns same `Id`), `GetByExternalIdAsync` hit and miss *(plan 12.2)*.
- [x] **R.6.2 (test)** Write `GameRepositoryTests` against Testcontainers. Cover `CreateAsync` (row inserted, no participant rows), `GetByIdAsync` hit and miss, `GetByGuidAsync` hit *(plan 12.2)*.
- [x] **R.6.3 (test)** Write `RoundMoveRepositoryTests` against Testcontainers. Cover `SubmitAsync` first-call success and second-call duplicate that must raise `ConflictException("move_already_submitted")` via the real unique constraint *(plan 12.2)*.
- [x] **R.6.4 (test)** Write `LeaderboardRepositoryTests` against Testcontainers. Cover `UpsertAfterGameAsync` first-call insert, second-call accumulation, and new-active-row-after-deactivation behaviour; `ResetModeAsync`; `GetTopAsync` ordering *(plan 12.2)*.
- [x] **R.6.5 (test)** Extend `LeaderboardRepositoryTests` for `GetScoreboardAsync`: only completed games, requested mode only, newest first, maximum 10, participants in seat order, PVE includes COMPUTER, and no games completed at or before the latest reset timestamp for that mode *(plan §12.2)*.

---

## Phase S — Application services

Depends on: Phase R interfaces merged.

### S.0 `ICurrentUser`

- [x] **S.0.1** Define `ICurrentUser { Guid Sub { get; } string Username { get; } string? Email { get; } }` in `RPSSL.Infrastructure/Abstractions/Common/ICurrentUser.cs` *(plan §1, §5 UserSyncService)*.
- [x] **S.0.2** Implement `CurrentUser : ICurrentUser` in `RPSSL.Api/Infrastructure/CurrentUser.cs` reading `sub` (as `Guid`), `preferred_username`, `email` from `IHttpContextAccessor.HttpContext.User`. Register as scoped in `RPSSL.Api/DependencyInjection.cs`.
- [x] **S.0.3** Add `IHttpContextAccessor` registration (`services.AddHttpContextAccessor()`) in `RPSSL.Api/DependencyInjection.cs` if not already present.

### S.1 `IGameClock`

- [x] **S.1.1** Define `IGameClock { DateTime UtcNow { get; } }` in `Abstractions/Game/IGameClock.cs` *(plan §5 IGameClock)*.
- [x] **S.1.2** Implement `SystemGameClock` returning `DateTime.UtcNow` in `RPSSL.Application/Services/`.
- [x] **S.1.3** Register as singleton in `DependencyInjection.cs`.

### S.2 `KeycloakConfiguration` extension + `IKeycloakAdminClient`

- [x] **S.2.1** Extend [`KeycloakConfiguration`](../rpssl-api/RPSSL/src/RPSSL.Api.AppConfiguration/Authentication/KeycloakConfiguration.cs) with `AdminClientId`, `AdminClientSecret`, `AdminBaseUrl` *(plan §13)*.
- [x] **S.2.2** Add the corresponding `Keycloak` block to `appsettings.Development.json` and `appsettings.json`. Use placeholder secret in committed files; real value via user-secrets / env.
- [x] **S.2.3** Define `IKeycloakAdminClient` in `Abstractions/External/` with `Task<KeycloakUserDto?> GetUserAsync(Guid externalId, CancellationToken)` *(plan §5)*. `KeycloakUserDto` defined as a record in the same file.
- [x] **S.2.4** Implement `KeycloakAdminClient` in `RPSSL.Application/External/` using typed `HttpClient` (registered via `AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>` — same pattern as `DistributedRandomProvider`). HTTP calls are made directly on the injected `HttpClient`. Service-account token is fetched via `POST {AdminBaseUrl}/realms/rpsls/protocol/openid-connect/token` and cached in-memory keyed off its expiry. Do **not** use `IHttpApiClient` *(plan §5, §1 pattern decision)*. Admin options bound via `KeycloakAdminOptions` in `RPSSL.Infrastructure/Models/Configuration/`.
- [x] **S.2.5** Register `IKeycloakAdminClient` via `AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>` in `RPSSL.Application/DependencyInjection.cs`.
- [x] **S.2.6** Grant the `rpsls-api-admin` service account the `view-users` role from the `realm-management` Keycloak client. Configured in `Docker/keycloak/realms/rpsls-realm.json` as a `service-account-rpsls-api-admin` user entry with `"clientRoles": { "realm-management": ["view-users"] }` so a fresh volume import applies the role automatically *(see [DEVELOPER_GUIDE.md §9](./DEVELOPER_GUIDE.md) and [DEPLOYMENT.md §6](./DEPLOYMENT.md) for diagnosis)*.
- [x] **S.2.7** `GetUserAsync` returns `null` on both `404 Not Found` and `403 Forbidden` — when the Admin API is unreachable or the service account lacks the role, the JIT path falls back to JWT claims (`username`, `email`) instead of throwing.

### S.3 `IUserSyncService`

- [x] **S.3.1** Define `IUserSyncService { Task<UserEntity> SyncCurrentUserAsync(CancellationToken); }` in `Abstractions/Users/` *(plan §5 UserSyncService)*.
- [x] **S.3.2** Implement `UserSyncService` in `RPSSL.Application/Services/Users/` reading `sub`, `preferred_username`, `email` from `ICurrentUser`.
- [x] **S.3.3** Implement the JIT path: `GetByExternalIdAsync` → if hit and JWT differs, `UpsertAsync`; if miss, `IKeycloakAdminClient.GetUserAsync` then `UpsertAsync` *(plan §5 step 1–2)*.
- [x] **S.3.4** Implement gating: throw `ForbiddenException("user_banned")` / `ForbiddenException("user_inactive")` *(plan §5 step 3)*.
- [x] **S.3.5** Cache the resolved entity per request (scoped DI field) to avoid re-querying *(plan §5 step 4)*.
- [x] **S.3.6** Register `IUserSyncService` (scoped) in `DependencyInjection.cs`.

### S.4 `IPlayerProfileService`

- [x] **S.4.1** Define `IPlayerProfileService` in `Abstractions/Players/` with `EnsureProfileAsync` and `GuardPlayableAsync` *(plan 5 PlayerProfileService)*. Updated: `EnsureProfileAsync` signature is `(int userId, string? displayName, CancellationToken)` — callers pass `currentUser.Username` so the display name is seeded on first creation.
- [x] **S.4.2** Implement `PlayerProfileService.EnsureProfileAsync` — idempotent: returns existing `PlayerEntity` or calls `IPlayerRepository.CreateForUserAsync(userId, displayName, ct)` passing the provided display name through.
- [x] **S.4.3** Implement `GuardPlayableAsync` — checks `is_inactive` (throw `ForbiddenException("player_inactive")`) and `is_suspended` + `suspended_until` (throw `ForbiddenException("player_suspended")`).
- [x] **S.4.4** Implement lazy suspension clear: when `is_suspended = true` AND `suspended_until <= clock.UtcNow`, call `IPlayerRepository.SetSuspensionAsync(false, …)` and continue *(plan §5)*.
- [x] **S.4.5** Register (scoped) in `DependencyInjection.cs`.

### S.5 `IGameNotifier` (interface only — implementation in Phase H)

- [x] **S.5.1** Define `IGameNotifier` in `Abstractions/Game/IGameNotifier.cs` with one method per server→client event row in §6: `LobbyState`, `GameStarted`, `RoundStarted`, `RoundResolved`, `ParticipantConnectionChanged`, `GameCompleted`, `GameAborted`. Each takes `Guid gameGuid` + the event DTO + `CancellationToken` *(plan §5, §6)*. A `NullGameNotifier` stub is registered in `RPSSL.Application` as a placeholder until Phase H wires `SignalRGameNotifier`.
- [x] **S.5.2** Define each event DTO (`LobbyStateDto`, `GameStartedDto`, `RoundStartedDto`, `RoundResolvedDto`, `GameCompletedDto`, `GameAbortedDto`, `ParticipantConnectionChangedDto`) in `RPSSL.Infrastructure/Models/Hub/HubDtos.cs`. Use only externally-visible Guids; never `int` IDs.
- [x] **S.5.3** Add `MoveAcknowledgedAsync(string connectionId, MoveAcknowledgedDto dto, CancellationToken ct)` to `IGameNotifier`. Implement in `SignalRGameNotifier` using `Clients.Client(connectionId)` (individual delivery — not the group). Add a no-op implementation in `NullGameNotifier` *(plan §5 IGameNotifier)*.
- [x] **S.5.4** Define `MoveAcknowledgedDto(short RoundNumber)` in `RPSSL.Infrastructure/Models/Hub/HubDtos.cs` *(plan §5 IGameNotifier)*.

### S.6 `IGamePersistenceService`

- [x] **S.6.1** Define `IGamePersistenceService` in `Abstractions/Game/` with `ResolveRoundAsync`, `CompleteGameAsync`, `AbortGameAsync` *(plan §5 GamePersistenceService)*.
- [x] **S.6.2** Define returned DTOs (`RoundResolutionDto`, `GameCompletionDto`) in `RPSSL.Infrastructure/Models/Game/Persistence/PersistenceDtos.cs`.
- [x] **S.6.3** Implement `GamePersistenceService.ResolveRoundAsync` opening a transaction with `SELECT … FOR UPDATE` on the `games` row *(plan §5 step 1, §9.2)*.
- [x] **S.6.4** In `ResolveRoundAsync`, fill missing moves: `RecordNoMoveAsync` for non-COMPUTER participants without a row; for the COMPUTER seat in PVE, draw via `IRandomChoiceProvider` and call `SubmitAsync` *(plan §5 step 3)*.
- [x] **S.6.5** Call `IGameRepository.GetPlayersForGameAsync(gameId)` to build an `int → Guid` map. Construct `PlayerMove` objects (with `Guid` player IDs), run `MoveProcessingEngine.PlayRound`, then `RoundScoringEngine.ScoreRoundResults`. Map Guid results back to `int` using the same map for `ScoreMoveAsync` and `UpdateAggregatesAsync` *(plan §5 step 4, §4 IGameRepository GetPlayersForGameAsync decision)*.
- [x] **S.6.6** Persist scores via `ScoreMoveAsync`; flip round state via `SetStateAsync(RoundState.Resolved, resolvedAt, isDraw)`; update `game_participants` aggregates via `UpdateAggregatesAsync` *(plan §5 steps 5–6)*.
- [x] **S.6.7** Implement `CompleteGameAsync`: compute final `MatchResults` per participant from accumulated `total_score`, set `games.status = Completed` + `is_draw` + `completed_at`, set per-participant `match_result`, then for every **human** participant call `IPlayerStatsRepository.UpsertAfterGameAsync` AND `ILeaderboardRepository.UpsertAfterGameAsync` (skip `players.id = 1`) — all in one transaction *(plan §5 CompleteGameAsync)*.
- [x] **S.6.8** Implement `AbortGameAsync` writing `status = Aborted`, `abort_reason`. When reason ∈ `{LobbyTimeout, MassDisconnect, PlayerAbandoned}`, for every human participant write `MatchResults.Loss` to BOTH `player_stats` AND `leaderboard` with `pointsDelta = 0`. Reasons `HostLeft` and `Admin` write **no** stats *(plan §5 AbortGameAsync, GAMEPLAY_PLAN §6)*.
- [x] **S.6.9** Register `IGamePersistenceService` (scoped) in `DependencyInjection.cs`.

### S.7 `IGameOrchestrator`

- [x] **S.7.1** Define `IGameOrchestrator` in `Abstractions/Game/` with the eight methods listed *(plan §5 GameOrchestrator)*.
- [x] **S.7.2** Define `GameOptions` in `RPSSL.Infrastructure/Models/Configuration/GameOptions.cs` (placed in Infrastructure, not AppConfiguration, to avoid circular references) with `LobbyTimeoutSeconds`, `RoundTimeoutSeconds`, `DefaultTotalRounds`, `TimerSweeperIntervalMs`, `TimerSweeperParallelism`. Bound from `Game` config section in `RPSSL.Api.AppConfiguration/DependencyInjection.cs` *(plan §13)*.
- [x] **S.7.3** Implement `GameOrchestrator.StartGameAsync(playerId, mode, expectedPlayers, ct)` wrapping `pg_advisory_xact_lock(@playerId)` + uniqueness check + `IGameRepository.CreateAsync` in a single transaction *(plan §9.1)*. PVE branch: status=Active, no lobby deadline, immediately create round 1.
- [x] **S.7.4** Implement `JoinAsync(joinToken, joinerPlayerId, ct)`: validate status=Pending, deadline not passed, joiner ≠ initiator, no other active game (advisory lock), lobby not full, then INSERT participant. If seats == expected_players, transactionally flip Pending→Active and call `StartFirstRoundAsync` (private) *(plan §9.1, §9.4)*.
- [x] **S.7.5** Implement `LeaveLobbyAsync(gameId, playerId, ct)`: explicit leave marks `left_at` and `is_connected=false`, broadcasts `LobbyState` while Pending, and does not release the one-active-game guard *(plan §7.2 row "leave")*.
- [x] **S.7.6** Implement `SubmitMoveAsync(gameId, roundNumber, playerId, move, ct)`: validate participant + current round + deadline, call `IRoundMoveRepository.SubmitAsync` (first-write-wins). After success, count submissions; if all in, call `IGamePersistenceService.ResolveRoundAsync` immediately and either start the next round or finish the game *(plan §5, §9.3)*.
- [x] **S.7.7** Implement `ResolveExpiredRoundAsync(roundId, ct)`: idempotent — short-circuit if round already `Resolved`. Look up game, call `ResolveRoundAsync`, then advance to next round or `CompleteGameAsync` *(plan §8 idempotency)*.
- [x] **S.7.8** Implement `ExpireLobbyAsync(gameId, ct)`: idempotent — short-circuit if game no longer `Pending`. Call `AbortGameAsync(LobbyTimeout)`, broadcast `GameAborted`.
- [x] **S.7.9** Implement `HandleParticipantConnectionAsync(gameId, playerId, connected, ct)`: call `SetConnectionAsync`, broadcast `ParticipantConnectionChanged`. Disconnects do NOT abort the game by themselves *(plan §6 hub lifecycle)*.
- [x] **S.7.10** Implement **mass-disconnect detection** at the start of every new round inside `StartFirstRoundAsync` / `AdvanceToNextRoundAsync`: count `is_connected = false` participants among non-`left_at` seats; if `disconnected * 2 > totalSeats`, call `AbortGameAsync(MassDisconnect)` and broadcast — do not start the round *(plan §5 GameOrchestrator, GAMEPLAY_PLAN §6)*.
- [x] **S.7.11** Round-creation helper sets `deadline_at = clock.UtcNow + GameOptions.RoundTimeoutSeconds`; lobby-creation helper sets `lobby_deadline = clock.UtcNow + GameOptions.LobbyTimeoutSeconds`.
- [x] **S.7.12** All orchestrator broadcasts go through `IGameNotifier` only — no direct `IHubContext` references *(plan §1)*.
- [x] **S.7.13** Register `IGameOrchestrator` (scoped) in `DependencyInjection.cs`.

### S.8 Tests

- [x] **S.8.1 (test)** `UserSyncServiceTests` — JIT hit (no drift), JIT hit (drift → upsert), JIT miss (Keycloak hit), JIT miss (Keycloak null → JWT fallback), banned/inactive throw `ForbiddenException`, second call uses scoped cache.
- [x] **S.8.2 (test)** `PlayerProfileServiceTests` — `EnsureProfileAsync` idempotency (existing profile returned, no create call); `EnsureProfileAsync` with username seeds display name on new profile; `EnsureProfileAsync` with null display name creates with null; lazy suspension clear; `GuardPlayableAsync` rejection codes.
- [x] **S.8.3 (test)** `GamePersistenceServiceTests` — `ResolveRoundAsync` PVE COMPUTER draw via `IRandomChoiceProvider`, missing-move fill via `RecordNoMoveAsync`, COMPUTER skip in `CompleteGameAsync`, `AbortGameAsync(HostLeft)` writes nothing, `AbortGameAsync(LobbyTimeout)` writes Loss for non-left participants, `AbortGameAsync(Admin)` writes nothing.
- [x] **S.8.4 (test)** `GameOrchestratorTests` — active-game-uniqueness rejection, PVE creates game + round 1, PVP lobby without round, `JoinAsync` auto-starts when last seat fills, `JoinAsync` rejects when joiner has active game, `ExpireLobbyAsync` short-circuits for non-Pending, aborts+broadcasts for Pending, `ResolveExpiredRoundAsync` short-circuits when already Resolved, mass-disconnect aborts without starting round.
- [x] **S.8.5** `IAdvisoryLockService` extracted to enable pure unit testing: `AcquireAsync` (pg_advisory_xact_lock) + `LockRowForUpdateAsync` (SELECT … FOR UPDATE). Implemented by `PostgresAdvisoryLockService`, registered scoped. Both `GameOrchestrator` and `GamePersistenceService` use it instead of calling Dapper directly.

### S.9 SignalR notification correctness (post-implementation fixes)

Bugs found during integration testing where `GameOrchestrator` was missing required notification calls, and hub DTOs had incorrect shapes. All require S.5.3 complete (`MoveAcknowledgedAsync` on `IGameNotifier`) before starting.

- [x] **S.9.1** Add `string connectionId` parameter to `SubmitMoveAsync` in `IGameOrchestrator` and `GameOrchestrator`. Update all callers (hub, tests). The hub passes `Context.ConnectionId` *(plan §5 SignalR notification contract)*.
- [x] **S.9.2** Fix `GameOrchestrator.SubmitMoveAsync` — after `IRoundMoveRepository.SubmitAsync` succeeds: (1) call `notifier.MoveAcknowledgedAsync(connectionId, new MoveAcknowledgedDto(roundNumber), ct)`; (2) if all seats have submitted, call `persistenceService.ResolveRoundAsync`; (3) call `notifier.RoundResolvedAsync` with the result; (4) if final round → `CompleteGameAsync` + `GameCompletedAsync`; else `AdvanceToNextRoundAsync` + `RoundStartedAsync` *(plan §5 SignalR notification contract)*.
- [x] **S.9.3** Fix `GameOrchestrator.ResolveExpiredRoundAsync` — after `ResolveRoundAsync`: (1) call `notifier.RoundResolvedAsync`; (2) if final round → `CompleteGameAsync` + `GameCompletedAsync`; else `AdvanceToNextRoundAsync` + `RoundStartedAsync`. No `MoveAcknowledged` in the sweeper path *(plan §5 SignalR notification contract)*.
- [x] **S.9.4** Fix `GameOrchestrator.BuildGameCompletedDto` (or equivalent mapping) — replace `Guid.Empty` with actual player GUIDs sourced from the participant list or `GameCompletionDto` *(plan §5 IGameNotifier)*.
- [x] **S.9.5** Fix `RoundResolvedDto` in `HubDtos.cs` — replace `CumulativeScores: IReadOnlyDictionary<Guid, int>` with `Scores: IReadOnlyList<RoundScoreDto>`; add `ResolvedAtUtc: DateTime`; rename `Result → RoundResult` in `PlayerMoveResultDto`; add `DisplayName: string` to `PlayerMoveResultDto` *(plan §6 corrected DTO shapes)*.
- [x] **S.9.6** Fix `ParticipantDto` in `HubDtos.cs` — rename `Username → DisplayName`; add `TotalScore: int`, `RoundsWon: short`, `RoundsLost: short`, `RoundsDrawn: short`, `MatchResult: MatchResult` *(plan §6 corrected DTO shapes)*. Update all usages: `LobbyStateDto`, `GameStartedDto`, `GameSnapshotDto`, `ParticipantConnectionChangedDto`.
- [x] **S.9.7** Resolve display names in the notification path — when building `RoundResolvedDto`, use the participant list already loaded by `ResolveRoundAsync` to populate `DisplayName` on each `PlayerMoveResultDto`. No additional DB call needed *(plan §6 corrected DTO shapes)*.

---

## Phase H — SignalR Hub

Depends on: S.5 (`IGameNotifier` interface) + S.7 (`IGameOrchestrator`).

- [x] **H.1** Add `Microsoft.AspNetCore.SignalR` package reference to `RPSSL.Api` (verify already present; if not, add).
- [x] **H.2** Create `GameHub : Hub` in `RPSSL.Api/Hubs/GameHub.cs` with `[Authorize(Policy = RpsslPolicies.RequireUser)]` *(plan §6)*.
- [x] **H.3** Implement `JoinGameGroup(Guid gameGuid)`: resolve player via `IUserSyncService` + `IPlayerRepository`, verify existing participant of that non-terminal game; on success clear/supersede `left_at` if needed, `Groups.AddToGroupAsync($"game:{gameGuid}")`, and call `orchestrator.HandleParticipantConnectionAsync(connected: true)`. Return current state snapshot *(plan §6 hub methods)*.
- [x] **H.4** Implement `LeaveGameGroup(Guid gameGuid)`: `Groups.RemoveFromGroupAsync` + `HandleParticipantConnectionAsync(connected: false)`. Does NOT mark `left_at`.
- [x] **H.5** Track `(connectionId → IReadOnlyList<(int gameId, int playerId)>)` in a small in-process map (concurrent dictionary on the hub or in a singleton `IConnectionRegistry`) so `OnDisconnectedAsync` can fan out connection-changed notifications without DB lookups *(plan §6 hub lifecycle)*. `IConnectionRegistry` defined in `RPSSL.Infrastructure/Abstractions/Common/`, implemented by `ConnectionRegistry` in `RPSSL.Api/Infrastructure/`.
- [x] **H.6** Implement `OnDisconnectedAsync`: for every (gameId, playerId) pair the connection was tracking, call `orchestrator.HandleParticipantConnectionAsync(connected: false)`. Clear the registry entry.
- [x] **H.7** Implement `SignalRGameNotifier : IGameNotifier` in `RPSSL.Api/Hubs/SignalRGameNotifier.cs` wrapping `IHubContext<GameHub>`. Each method calls `Clients.Group($"game:{gameGuid}").SendAsync("EventName", dto, ct)`. Event names exactly match plan §6 table *(plan §5 IGameNotifier, §6)*.
- [x] **H.8** Register `GameHub` and `IGameNotifier → SignalRGameNotifier` (singleton for the notifier; hub registered automatically) in `Program.cs` / `DependencyInjection.cs`. `SignalRGameNotifier` registered last to override `NullGameNotifier` from Application layer. JWT `OnMessageReceived` extended to read `access_token` from query string for WebSocket handshake.
- [x] **H.9** `app.MapHub<GameHub>("/hubs/game")` in `Program.cs` after `MapControllers` *(plan §6)*.
- [x] **H.10 (test)** `GameHubTests` using `WebApplicationFactory<Program>` + `HubConnectionBuilder`: two connected clients in the same group both receive `RoundStarted` and `RoundResolved` *(plan §12.2)*.
- [x] **H.11** Fix `GameHub.JoinGameGroup` — replace `GameSnapshotDto` (3-field stub) return type with a full `GameStateDto`-compatible response. Inject `IGameFacadeService` into `GameHub` and call `GetStateAsync(gameGuid, currentUserContext)` after verifying participation. Return value must match the shape of REST `GET /v2/games/{guid}/state` so the UI `gameClient.joinGame()` can seed the reducer identically to a REST rehydration *(plan §6 hub methods)*.
- [x] **H.12** Confirm `SignalRGameNotifier.MoveAcknowledgedAsync` (S.5.3) is the sole implementation of individual-connection delivery and is correctly wired through S.9.2. No additional hub changes required beyond H.11 *(plan §5 IGameNotifier)*.

---

## Phase T — Timer sweeper

Depends on: S.7.

- [x] **T.1** Create `GameTimerSweeperService : BackgroundService` in `RPSSL.Api/HostedServices/GameTimerSweeperService.cs` *(plan §8)*.
- [x] **T.2** Loop driven by `PeriodicTimer(TimeSpan.FromMilliseconds(GameOptions.TimerSweeperIntervalMs))`. Read the interval from injected `IOptions<GameOptions>`.
- [x] **T.3** Each tick: resolve scoped `IServiceScope`, fetch `IGameRepository`, `IRoundRepository`, `IGameOrchestrator`, `IGameClock`. Read `nowUtc` from the clock (do NOT use `DateTime.UtcNow` directly — testability).
- [x] **T.4** Round pass: `roundRepo.GetExpiredActiveRoundsAsync(nowUtc)` then `Parallel.ForEachAsync` with `MaxDegreeOfParallelism = GameOptions.TimerSweeperParallelism` calling `orchestrator.ResolveExpiredRoundAsync(r.Id)`. Catch & log per item; never throw out of the loop *(plan §8)*.
- [x] **T.5** Lobby pass: same pattern with `gameRepo.GetExpiredLobbiesAsync(nowUtc)` → `orchestrator.ExpireLobbyAsync`.
- [x] **T.6** Honor `stoppingToken` on the outer loop, both DB calls, and the inner `Parallel.ForEachAsync`.
- [x] **T.7** Register via `services.AddHostedService<GameTimerSweeperService>()` in `Program.cs`.
- [x] **T.8 (test)** `GameTimerSweeperTests` — expired lobby triggers `ExpireLobbyAsync`; frozen clock value passed to both repo calls; exception per item swallowed, no propagation; no items = no orchestrator calls *(plan §12.2)*.
- [x] **T.9 (test)** Round-expiry sweeper analogue: expired round triggers `ResolveExpiredRoundAsync`; exception swallowed; no propagation.

---

## Phase A — v2 API endpoints

Depends on: S, H, T. All endpoints under `/v2`, all `[Authorize(Policy = RpsslPolicies.RequireUser)]` unless explicitly admin.

### Architecture constraints (enforced from this phase onward)

- **DTOs in Core.** All v2 response DTOs (`UserDto`, `PlayerDto`, `MeDto`, `ActiveGameDto`, `GameDto`, `LobbyDto`, `JoinResultDto`, `ParticipantStateDto`, `CurrentRoundDto`, `GameStateDto`, `LeaderboardEntryResponseDto`) live in `RPSSL.Core/DTOs/Game/GameDtos.cs`. DTOs are plain records.
- **No entities in controllers.** Controllers never import, instantiate, or inspect `*Entity` types. Entity-to-DTO mapping and any orchestration requiring entity IDs lives exclusively in Application-layer facade services.
- **Facade service pattern.** Three controller-facing facades (all interfaces in `RPSSL.Infrastructure/Abstractions/`, implementations in `RPSSL.Application/Services/`):
  - `IUserFacadeService` — user/player identity reads and writes.
  - `IGameFacadeService` — game lifecycle (start / join / leave / move / state). Injects `IApiUrlBuilder` for join URL construction.
  - `IAdminFacadeService` — ban / unban / suspend / unsuspend operations.
- **`IApiUrlBuilder`** declared in `RPSSL.Infrastructure/Abstractions/Common/`, implemented as `ApiUrlBuilder` in `RPSSL.Api/Infrastructure/` (wraps `IHttpContextAccessor` — the only Api-layer implementation, same exception rule as `CurrentUser`).
- **Route parameters over query parameters.** Identifiers and required filters are route segments (`{mode}`, `{top?}`), not query strings.

### A.0 Cross-cutting

- [x] **A.0.1** Confirm `JsonStringEnumConverter` registered globally so `GameMode` strings (`"Pve"`, `"Pvp"`, `"PvpMultiplayer"`) round-trip *(plan §7.4)*.
- [x] **A.0.2** Place v2 controllers under `RPSSL.Api/Controllers/v2/` and wire API versioning so v1 routes are untouched *(plan §2)*.
- [x] **A.0.3** Confirm FluentValidation pipeline picks up `IBaseValidatedRequest` for new request DTOs *(plan §7.4)*.
- [x] **A.0.4** Create/move all v2 response records into `RPSSL.Core/DTOs/Game/GameDtos.cs`; no response DTOs remain under `RPSSL.Infrastructure/Models/Game/`.
- [x] **A.0.5** Define `IApiUrlBuilder` in `RPSSL.Infrastructure/Abstractions/Common/`, implement `ApiUrlBuilder` in `RPSSL.Api/Infrastructure/`, register as scoped in `RPSSL.Api/DependencyInjection.cs`.
- [x] **A.0.6** Define `IUserFacadeService`, `IAdminFacadeService` in `RPSSL.Infrastructure/Abstractions/Users/`; `IGameFacadeService` in `RPSSL.Infrastructure/Abstractions/Game/`. Implement `UserFacadeService`, `AdminFacadeService` in `RPSSL.Application/Services/Users/`; `GameFacadeService` in `RPSSL.Application/Services/Game/`. Register all three as scoped in `RPSSL.Application/DependencyInjection.cs`.
- [x] **A.0.7** Update `ILeaderboardAdminService.ResetModeAsync` to remove `byUserId` parameter — `LeaderboardAdminService` resolves it internally via `IUserSyncService`.

### A.1 Identity & profile (`UsersController`, `PlayersController`)

- [x] **A.1.1** `GET /v2/users/me` → `MeDto`. Controller calls only `IUserFacadeService.GetMeAsync`. Facade composes user sync, player lookup, active game lookup and maps all to DTO internally.
- [x] **A.1.2** `POST /v2/players/me/profile` → `PlayerDto`. Controller calls only `IUserFacadeService.EnsureProfileAsync`. Passes `currentUser.Username` as display name seed; returns the DTO for the existing or newly-created profile.
- [x] **A.1.2a** `PATCH /v2/players/me/profile` → `PlayerDto`. Accepts `{ "displayName": "string" }` (2–64 chars, `UpdateDisplayNameRequest` + `UpdateDisplayNameRequestValidator`). Controller calls `IUserFacadeService.UpdateDisplayNameAsync`. Returns `404` if no profile exists yet.
- [x] **A.1.3** `POST /v2/players/me/deactivate` → `204`. Controller calls only `IUserFacadeService.DeactivateCurrentPlayerAsync`.
- [x] **A.1.4** `POST /v2/players/me/reactivate` → `204`. Controller calls only `IUserFacadeService.ReactivateCurrentPlayerAsync`.
- [x] **A.1.5** `POST /v2/users/me/deactivate` → `204`. Controller calls only `IUserFacadeService.DeactivateCurrentUserAsync`. Token revocation explicitly out of scope.
- [x] **A.1.6** `POST /v2/users/me/reactivate` → `204`. Controller calls only `IUserFacadeService.ReactivateCurrentUserAsync`.

### A.2 Game lifecycle (`GamesController`)

- [x] **A.2.1** `POST /v2/games/pve` → `GameDto`. Controller calls only `IGameFacadeService.StartPveAsync`. Facade resolves player, calls orchestrator, maps entity to DTO *(plan §7.2)*.
- [x] **A.2.2** `POST /v2/games/pvp` → `LobbyDto`. Controller calls only `IGameFacadeService.StartPvpAsync`. Facade uses `IApiUrlBuilder` for `joinUrl`.
- [x] **A.2.3** `POST /v2/games/multiplayer` with `CreateMultiplayerRequest { expectedPlayers }`. Validate `expectedPlayers ∈ [3..9]`. Controller calls only `IGameFacadeService.StartMultiplayerAsync`.
- [x] **A.2.4** `POST /v2/games/join/{joinToken}` → `GameDto` (auto-started) or `LobbyDto`. Controller calls `IGameFacadeService.JoinAsync`; inspects `JoinResultDto.Game`/`.Lobby` to choose response shape.
- [x] **A.2.5** `POST /v2/games/{gameGuid}/leave` → `204`. Controller calls only `IGameFacadeService.LeaveAsync`.
- [x] **A.2.6** `POST /v2/games/{gameGuid}/rounds/{n}/move` with `SubmitMoveRequest { move }` → `204`. Controller calls only `IGameFacadeService.SubmitMoveAsync`.
- [x] **A.2.7** `GET /v2/games/{gameGuid}/state` → `GameStateDto`. Controller calls only `IGameFacadeService.GetStateAsync`. Facade composes all sub-queries and maps to DTO.

### A.3 Leaderboard & admin (`LeaderboardController`, `AdminController`)

- [x] **A.3.1** `GET /v2/leaderboard/{mode}/{top?}` → `IReadOnlyList<LeaderboardEntryResponseDto>`. `mode` is a required route segment (enum); `top` is an optional route segment defaulting to 10, clamped 1..100. Controller currently requires `RpsslPolicies.RequireUser` at class level and maps `LeaderboardEntryDto` projections to response DTOs.
- [x] **A.3.2** `POST /v2/leaderboard/reset` `[RequireAdmin]` with `ResetLeaderboardRequest { gameMode, reason? }`: controller calls `ILeaderboardAdminService.ResetModeAsync(mode, reason)` — no `byUserId` on the wire; service resolves it internally.
- [x] **A.3.2a** Add `GET /v2/leaderboard/{mode}/scoreboard` `[RequireUser]` returning `IReadOnlyList<ScoreboardMatchResponseDto>`. It returns at most 10 completed matches for the selected mode after the latest reset cutoff and exposes mode, completed time, participants, winner/draw result, and final scores *(plan §7.3)*.
- [x] **A.3.2b** Route scoreboard reads through a facade/service boundary rather than injecting repositories directly into the controller. If touching `LeaderboardController`, use the same change to remove direct repository orchestration from existing leaderboard reads where practical *(plan §3, §7.3)*.
- [x] **A.3.3** `POST /v2/admin/users/{userGuid}/ban` `[RequireAdmin]` with `BanRequest { reason }`. Controller calls only `IAdminFacadeService.BanUserAsync`.
- [x] **A.3.4** `POST /v2/admin/users/{userGuid}/unban` `[RequireAdmin]`. Controller calls only `IAdminFacadeService.UnbanUserAsync`.
- [x] **A.3.5** `POST /v2/admin/players/{playerGuid}/suspend` `[RequireAdmin]` with `SuspendRequest { suspendedUntil, reason }`. Controller calls only `IAdminFacadeService.SuspendPlayerAsync`.
- [x] **A.3.6** `POST /v2/admin/players/{playerGuid}/unsuspend` `[RequireAdmin]`. Controller calls only `IAdminFacadeService.UnsuspendPlayerAsync`.

### A.4 Error handling & validation

- [x] **A.4.1** Add a `ConflictException` mapping branch to `GlobalErrorHandler` returning `409` with `{ error: ex.Code, message: ex.Message }`.
- [x] **A.4.2** Add `FluentValidation` validators for `CreateMultiplayerRequest` (range 3..9), `SubmitMoveRequest` (Move enum != None && != Forfeit), `ResetLeaderboardRequest` (GameMode enum), `BanRequest`/`SuspendRequest` (non-empty reason / future timestamp).
- [x] **A.4.3** `JsonStringEnumConverter` configured in `Program.cs` for request body parsing and in `DependencyInjection.cs` for SignalR `AddJsonProtocol`.
- [x] **A.4.4** Update the gameplay conflict/forbidden error contract *(plan §7.4, §9.1)*: `active_game_exists` responses include `activeGame: ActiveGameDto`; `player_suspended` responses include `suspendedUntil`. Existing generic `ConflictException` behavior remains unchanged for other 409 cases.

### A.5 Tests

- [x] **A.5.1 (test)** `UsersControllerTests` — mocks only `IUserFacadeService`; `/v2/users/me` returns `activeGame=null` when none, populated when one exists; banned user returns `403`.
- [x] **A.5.2 (test)** `GamesControllerTests` — mocks only `IGameFacadeService`; `POST /v2/games/pve` conflict returns `409`; submit duplicate returns `409`.
- [x] **A.5.3 (test)** `LeaderboardControllerTests` — route URLs (`/v2/leaderboard/{mode}/{top?}`); `top` clamped to 100, mode missing returns non-200, default `top=10`, unauthenticated returns `401`.
- [x] **A.5.4 (test)** `AdminControllerTests` — non-admin returns `403`; admin reset calls `ILeaderboardAdminService.ResetModeAsync(mode, reason)` (no userId arg) and returns `204`; ban uses `IAdminFacadeService`.
- [x] **A.5.4a (test)** Add `LeaderboardControllerTests` for scoreboard: authenticated request returns `200` with the facade result, unauthenticated request returns `401`, invalid/missing mode is non-OK, and response JSON contains only GUIDs/string fields needed by the UI *(plan §12.5)*.
- [x] **A.5.4b (test)** Add `LeaderboardFacadeServiceTests` with the mandatory `MockSetup` inner class. Cover scoreboard DTO mapping, participant ordering, empty results after reset cutoff, and that reset remains delegated to the existing leaderboard reset service rather than a new scoreboard reset operation *(plan §12.3)*.
- [x] **A.5.5 (test)** v1 regression gate: existing `RPSSL.Api.Tests` pass unchanged.
- [x] **A.5.6 (test)** `PlayersControllerTests` — `PATCH /v2/players/me/profile` valid name → `200`; empty name → `400`; name > 64 chars → `400`; player profile not found → `404`; `POST /v2/players/me/profile` returns username as seeded display name.
- [x] **A.5.7 (test)** `UserFacadeServiceTests` — `EnsureProfileAsync` passes `currentUser.Username` to `IPlayerProfileService.EnsureProfileAsync`; `UpdateDisplayNameAsync` throws `NotFoundException` when no player profile; `UpdateDisplayNameAsync` happy path calls `IPlayerRepository.UpdateDisplayNameAsync` and returns correct `PlayerDto`.

---

## Phase R — Cross-cutting Refactors

### R.1 Remove "V2" from all names

- [x] **R.1.1** `RPSSL.Core/DTOs/V2/GameV2Dtos.cs` deleted; content moved to `RPSSL.Core/DTOs/Game/GameDtos.cs` (namespace `RPSSL.Core.DTOs.Game`).
- [x] **R.1.2** `RPSSL.Infrastructure/Models/Game/V2/Requests/GameV2Requests.cs` deleted; content moved to `RPSSL.Infrastructure/Models/Game/Requests/GameRequests.cs` (namespace `RPSSL.Infrastructure.Models.Game.Requests`).
- [x] **R.1.3** `RPSSL.Infrastructure/Models/Game/V2/GameV2Dtos.cs` (empty stub) deleted.
- [x] **R.1.4** All controller, service, interface, and test files updated to reference new namespaces. No file, class, or namespace contains "V2".
- [x] **R.1.5** Test files renamed: `AdminV2ControllerTests` → `AdminControllerTests`, `GamesV2ControllerTests` → `GamesControllerTests`, `LeaderboardV2ControllerTests` → `LeaderboardControllerTests`, `UsersV2ControllerTests` → `UsersControllerTests`.

### R.2 Per-call `SyncCurrentUserAsync` elimination

- [x] **R.2.1** `ICurrentUserContext` created in `RPSSL.Infrastructure/Abstractions/Users/` with `IsAuthenticated`, `UserId`, `UserGuid`, `Username`.
- [x] **R.2.2** `ICurrentUserContextSetter` created in `RPSSL.Infrastructure/Abstractions/Users/` with `void Set(UserEntity user)` — injected only by `UserSyncMiddleware`.
- [x] **R.2.3** `CurrentUserContext` created in `RPSSL.Application/Services/Users/` — scoped, implements both interfaces. Registered as `AddScoped<CurrentUserContext>()` with alias registrations for both interfaces pointing to the same instance.
- [x] **R.2.4** `UserSyncMiddleware` created in `RPSSL.Api/Middlewares/` — runs after `UseRpsslAuthentication()`, calls `IUserSyncService.SyncCurrentUserAsync` once if `User.Identity.IsAuthenticated && !currentUserContext.IsAuthenticated`, sets context via `ICurrentUserContextSetter`.
- [x] **R.2.5** `UserFacadeService`, `GameFacadeService`, `AdminFacadeService`, `LeaderboardAdminService` — all `IUserSyncService` injections replaced with `ICurrentUserContext`.
- [x] **R.2.6** `GameHub` — sync moved to `OnConnectedAsync` (single call per connection); `JoinGameGroup`/`LeaveGameGroup` read `playerId` from `Context.Items["PlayerId"]`.
- [x] **R.2.7** Controller integration tests — `TestCurrentUserContext` stub (pre-authenticated, no-op `Set`) registered as `ICurrentUserContext` + `ICurrentUserContextSetter` singleton in each test `ConfigureTestServices`; middleware skips sync when `IsAuthenticated = true`.

---

## Phase B — Bug Fixes

### B.1 JWT claim mapping

- [x] **B.1.1** Set `JwtBearerOptions.MapInboundClaims = false` in `RPSSL.Api.AppConfiguration/DependencyInjection.cs` so that raw JWT claim names (`"sub"`, `"preferred_username"`, `"email"`) are preserved on the `ClaimsPrincipal`. Without this, .NET remaps `"sub"` → `ClaimTypes.NameIdentifier` causing `CurrentUser.Sub` to throw `"sub claim missing from token"` at runtime ([ADR-0012](./adr/ADR-0012-map-inbound-claims-false.md)).
- [x] **B.1.2** Fix `CurrentUser.Email` in `RPSSL.Api/Infrastructure/CurrentUser.cs` to use `FindFirstValue("email")` (raw JWT name) instead of `FindFirstValue(ClaimTypes.Email)` (URN) — the URN is never populated when `MapInboundClaims = false`.

### B.2 `NpgsqlOperationInProgressException` — shared singleton connection

- [x] **B.2.1** Replace the singleton `IDbConnection` / `NpgsqlConnection` registration in `RPSSL.Application/DependencyInjection.cs` with a singleton `NpgsqlDataSource` + scoped `IDbConnection` factory pattern. `NpgsqlDataSource.Create(connStr)` is registered as a singleton (owns the connection pool); `IDbConnection` is registered as scoped using a factory that calls `dataSource.CreateConnection()` + `Open()`. Each HTTP request scope and each `GameTimerSweeperService` tick scope gets its own physical connection, eliminating the `NpgsqlOperationInProgressException` that occurs when the sweeper holds the shared singleton connection open (running its round/lobby `SELECT`) while a concurrent `UserSyncMiddleware` invocation tries to use the same connection via `UserRepository`.
- [x] **B.2.2** Remove the inline `// …` comments that were left in `RPSSL.Application/DependencyInjection.cs` explaining the fix — per the no-comments-in-code rule (plan §1), intent is documented here and in `DEVELOPER_GUIDE.md §9`, not inline.

### B.3 `users_pkey` violation — IDENTITY sequence desynced by COMPUTER seed row

- [x] **B.3.1** Add `SELECT setval(pg_get_serial_sequence('users', 'id'), (SELECT MAX(id) FROM users))` and the equivalent for `players` to `scripts/sql_scripts/DB_INIT_PG.sql`, immediately after the two `INSERT … OVERRIDING SYSTEM VALUE` seed rows. Root cause: `GENERATED BY DEFAULT AS IDENTITY` does not advance the implicit sequence when rows are inserted with `OVERRIDING SYSTEM VALUE`. The COMPUTER system user/player is seeded with `id = 1`, leaving the sequence at `1`. The first real-user `UpsertAsync` (which omits `id` from the column list and relies on the sequence) receives `id = 1` from the sequence and collides with the COMPUTER row → `23505 users_pkey`. See [DEVELOPER_GUIDE.md §9](./DEVELOPER_GUIDE.md) troubleshooting entry.
- [x] **B.3.2** Apply the sequence fix to the live database without a volume wipe: `docker exec rpsls-postgres psql -U rpsls -d rpsls -c "SELECT setval(pg_get_serial_sequence('users', 'id'), (SELECT MAX(id) FROM users)); SELECT setval(pg_get_serial_sequence('players', 'id'), (SELECT MAX(id) FROM players));"` — confirmed sequences advance to 2 for both tables.

### B.4 Backend-owned gameplay gates

- [x] **B.4.1** Replace the id-only active-game lookup used by the create/join guard with `IGameParticipantRepository.GetActiveGameForPlayerAsync(int playerId, ct) → Task<GameEntity?>` *(plan §4 Games, §9.1)*. The query filters `games.status IN (Pending, Active)` and intentionally does not treat `left_at` as release; it returns the `games` row so the service can expose `gameGuid`, `mode`, `status`, `totalRounds`, and `startedAt` externally.
- [x] **B.4.2** Add an active-game conflict exception or extend `ConflictException` with optional structured details *(plan §7.4, §9.1)*. For `active_game_exists`, `GlobalErrorHandler` must return `409` with `{ error, message, activeGame }`, where `activeGame` is an `ActiveGameDto`. Do not change generic 409 bodies for unrelated conflicts such as `move_already_submitted`.
- [x] **B.4.3** Update `GameOrchestrator.StartGameAsync` and `JoinAsync` to use the full active-game lookup and throw the structured `active_game_exists` conflict before any game, participant, or round row is created *(plan §9.1)*. The advisory lock remains per-player and transaction-scoped.
- [x] **B.4.4** Ensure `GameFacadeService.StartPveAsync`, `StartPvpAsync`, `StartMultiplayerAsync`, and `JoinAsync` resolve a playable player before calling the orchestrator *(plan §5 PlayerProfileService, §7.2)*. Suspended players must receive `403 player_suspended` and must not create or join a game.
- [x] **B.4.5** Add a structured suspension error path *(plan §5 PlayerProfileService, §7.4)*. `GuardPlayableAsync` should return lazy-clear success for expired suspensions, and should throw a structured forbidden exception for active suspensions. `GlobalErrorHandler` must serialize `{ error: "player_suspended", message, suspendedUntil }`.
- [x] **B.4.6 (test)** Extend `GameOrchestratorTests` to verify the active-game conflict includes the existing game's external `Guid` and that the guard runs before any create/join write. Cover PVE, PVP, multiplayer, and join-by-token paths where practical through shared setup *(plan §12.3)*.
- [x] **B.4.7 (test)** Extend `PlayerProfileServiceTests` / `GameFacadeServiceTests` to verify active suspensions block `StartPveAsync`, `StartPvpAsync`, `StartMultiplayerAsync`, and `JoinAsync` before the orchestrator is called; expired suspensions still lazy-clear and proceed *(plan §5, §12.3)*.
- [x] **B.4.8 (test)** Extend `GamesControllerTests` to assert `409 active_game_exists` bodies include `activeGame.gameGuid`, and `403 player_suspended` bodies include `suspendedUntil` for create and join endpoints *(plan §7.4, §12.5)*.

---

## Phase V — Verification

Depends on: A complete, T running, H wired.

These mirror [BACKEND_PLAN §11](./BACKEND_PLAN.md) end-to-end walk-throughs and §12.3 manual checklist. Each requires a fresh DB.

- [ ] **V.1** Authenticated PVE happy path (5 rounds → `RoundStarted`/`RoundResolved` x5 → `GameCompleted` → `vw_leaderboard` row appears for the human, none for COMPUTER) *(plan §11.1)*.
- [ ] **V.1a** Scoreboard after completed PVE: after V.1, `GET /v2/leaderboard/Pve/scoreboard` returns the game as the newest row with the human and COMPUTER participants, final scores, completed timestamp, and match result. After `POST /v2/leaderboard/reset` for `Pve`, the same scoreboard endpoint returns an empty array until another PVE game completes *(plan §7.3)*.
- [ ] **V.2** PVP with lobby auto-start (two browsers, share `joinUrl`, second join fills seat → `GameStarted` + `RoundStarted(1)` to both) *(plan §11.2)*.
- [ ] **V.3** PVP lobby timeout default loss (create lobby, wait 2 min, no joiner → `GameAborted(LobbyTimeout)` + initiator `losses++` on **both** `player_stats` and `leaderboard`) *(plan §11.3)*.
- [ ] **V.4** Multiplayer 5-player game, mid-round disconnect → `ParticipantConnectionChanged(false)` → no-move row recorded → reconnect mid-game → `ParticipantConnectionChanged(true)` → next round normal *(plan §11.4)*.
- [ ] **V.5** Multiplayer mass disconnect (4/6 drop after round 2 → orchestrator preempts round 3 with `MassDisconnect` abort, default-loss writes for all 6 non-`left_at` participants) *(plan §11.5)*.
- [ ] **V.6** Active-game uniqueness rejection (`POST /v2/games/pve`, `/pvp`, `/multiplayer`, and `/join/{joinToken}` while in active or pending game returns `409 active_game_exists` with `activeGame.gameGuid` populated for rejoin) *(plan §12.3 item 7)*.
- [ ] **V.7** Admin ban (`POST /v2/users/{guid}/ban` then any v2 call as that user → `403 user_banned`) *(plan §12.3 item 8)*.
- [ ] **V.8** Active suspension gate (`suspended_until = now + 60s`, attempt `/pve`, `/pvp`, `/multiplayer`, and `/join/{joinToken}` → `403 player_suspended` with `suspendedUntil`; no game or participant row created) *(plan §12.3 item 9)*.
- [ ] **V.8a** Suspension lazy expiry (`suspended_until = now + 5s`, attempt play after 6s → succeeds, `is_suspended` cleared) *(plan §12.3 item 10)*.
- [ ] **V.9** Sweeper crash-recovery: kill the API mid-game with a Pending lobby past its deadline; restart; observe the next sweeper tick aborts the lobby correctly *(plan §8 properties)*.
- [ ] **V.10** Move secrecy: in PVP, both clients submit moves; assert no `RoundStarted` or intermediate event leaks an opponent's move; only `RoundResolved` reveals both *(plan §0 anchor decision)*.
- [ ] **V.11** Reconnect via `GET /v2/games/{guid}/state`: kill the SignalR socket mid-game, re-`JoinGameGroup`, fetch state, confirm participants/scores/current round all match server truth *(plan §7.2)*.

---

## Phase D — Documentation upkeep

- [ ] **D.1** When all R/S/H/T/A/V tasks are `[x]`, post the completion summary in chat (see Instructions item 6).
- [ ] **D.2** If any deviation from `BACKEND_PLAN.md` was required, edit the plan to match reality **in the same PR** as the deviation, and update the §16 open-items list if a new follow-up was discovered.
- [ ] **D.3** Cross-link the merged PR(s) from `BACKEND_PLAN.md` §10 (Phase plan table) so future readers can trace plan → tasks → code.
- [x] **D.4** After scoreboard implementation, update `docs/api/API_REFERENCE.md`, `docs/DATABASE.md`, `docs/GAMEPLAY_PLAN.md`, `docs/UI_PLAN.md`, `docs/UI_PLAN_TASKS.md`, `docs/INDEX.md`, and `docs/diagrams/api-overview.html` if endpoint/schema/diagram coverage changes. Documentation is mandatory before merge.
