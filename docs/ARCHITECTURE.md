# Architecture Overview — RPSSL

> **Navigation**: [Index](INDEX.md) · [Developer Guide](DEVELOPER_GUIDE.md) · [Database](DATABASE.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [Game Rules](GAME_RULES.md) · [Deployment](DEPLOYMENT.md)

---

## 1. Solution Layer Diagram

The backend is a .NET 10 (`net10.0`) solution split into five projects with strict, one-directional dependency rules. No circular references are permitted.

```text
┌─────────────────────────────────────┐
│            RPSSL.Api                │ ── HTTP controllers, Swagger, middleware,
│   (+ RPSSL.Api.AppConfiguration)    │    SignalR hub, hosted services
└───────────────┬─────────────────────┘
                │ resolves via DI only
                ▼
┌─────────────────────────────────────┐
│         RPSSL.Application           │ ── All service implementations, repositories
│                                     │    (Dapper/Npgsql), external HTTP clients
└───────┬──────────────┬──────────────┘
        │ implements   │ reads
        ▼              ▼
┌───────────────┐  ┌──────────────────┐
│ RPSSL.Infra-  │  │   RPSSL.Core     │ ── Pure domain: entities, enums, game rules,
│ structure     │──►                  │    Result<T>, DTOs. Zero external dependencies.
│               │  │                  │
└───────────────┘  └──────────────────┘
  shared contracts    domain kernel
  (interfaces +
   request models)
```

### Dependency Rules

| From | To | Rule |
|------|----|------|
| `RPSSL.Api` | `RPSSL.Application` | Controllers resolve facades via DI only — never `new ServiceImpl()`. |
| `RPSSL.Api` | `RPSSL.Infrastructure` | Controllers receive request models and return DTOs from the shared contract layer. |
| `RPSSL.Api` | `RPSSL.Api.AppConfiguration` | Auth + policy wiring delegated to configuration project. |
| `RPSSL.Application` | `RPSSL.Infrastructure` | Implements every interface defined there; holds no interface definitions itself. |
| `RPSSL.Application` | `RPSSL.Core` | Reads entities, enums, domain rules (`MoveProcessingEngine`, `RoundScoringEngine`). |
| `RPSSL.Infrastructure` | `RPSSL.Core` | Interfaces reference `Core` enums and DTOs. |
| `RPSSL.Core` | *(none)* | Keep domain logic free of application, infrastructure, and API dependencies. |

> 📊 **Interactive diagram**: [docs/diagrams/architecture-layers.html](diagrams/architecture-layers.html)

---

## 2. Project Contents

### RPSSL.Core
Pure domain logic. No framework references.

| Namespace | Contents |
|-----------|---------|
| `RPSSL.Core.Entities.*` | `UserEntity`, `PlayerEntity`, `GameEntity`, `RoundEntity`, `RoundMoveEntity`, `LeaderboardEntity`, etc. |
| `RPSSL.Core.Enums` | `GameMode`, `GameStatus`, `RoundState`, `Move`, `RoundResults`, `MatchResults`, `AbortReason` |
| `RPSSL.Core.Game.Rules` | `MoveProcessingEngine` (win/loss/draw logic), `RoundScoringEngine` |
| `RPSSL.Core.Game.Results` | `RoundResult`, `RoundStats`, `GameResult` |
| `RPSSL.Core.DTOs.*` | All response DTOs (`MeDto`, `GameDto`, `GameStateDto`, `LeaderboardEntryResponseDto`, …) |
| `RPSSL.Core.Common` | `Result<T>` pattern |

### RPSSL.Infrastructure
Shared contracts only — no implementations.

| Namespace | Contents |
|-----------|---------|
| `RPSSL.Infrastructure.Abstractions.Users` | `IUserRepository`, `IUserSyncService`, `IUserFacadeService`, `IAdminFacadeService`, `ICurrentUserContext`, `ICurrentUserContextSetter` |
| `RPSSL.Infrastructure.Abstractions.Players` | `IPlayerRepository`, `IPlayerStatsRepository`, `IPlayerProfileService` |
| `RPSSL.Infrastructure.Abstractions.Game` | `IGameRepository`, `IGameParticipantRepository`, `IRoundRepository`, `IRoundMoveRepository`, `ILeaderboardRepository`, `ILeaderboardResetRepository`, `IGameOrchestrator`, `IGamePersistenceService`, `IGameFacadeService`, `IGameProvider`, `IGameNotifier`, `IGameClock`, `ILeaderboardAdminService`, `IRandomChoiceProvider`, `IPlayRoundResultFactory` |
| `RPSSL.Infrastructure.Abstractions.Common` | `IAdvisoryLockService`, `IApiUrlBuilder`, `IConnectionRegistry`, `IHttpApiClient` |
| `RPSSL.Infrastructure.Abstractions.External` | `IKeycloakAdminClient`, `IRandomProvider` |
| `RPSSL.Infrastructure.Models.*` | Request models, FluentValidation validators, SignalR hub payload models, configuration option records |

### RPSSL.Application
All service implementations. Every new service goes here.

| Namespace | Contents |
|-----------|---------|
| `RPSSL.Application.Services.Users` | `UserSyncService`, `UserFacadeService`, `AdminFacadeService`, `CurrentUserContext` |
| `RPSSL.Application.Services.Players` | `PlayerProfileService` |
| `RPSSL.Application.Services.Game` | `GameOrchestrator`, `GameFacadeService`, `GamePersistenceService`, `GameProvider`, `LeaderboardAdminService`, `RandomChoiceProvider`, `NullGameNotifier` |
| `RPSSL.Application.Services.External` | `DistributedRandomProvider`, `RandomProvider` |
| `RPSSL.Application.Services` | `PostgresAdvisoryLockService`, `SystemGameClock` |
| `RPSSL.Application.Data.Database.Repositories` | All Dapper repository implementations |

### RPSSL.Api
HTTP surface and hosting.

| Namespace | Contents |
|-----------|---------|
| `RPSSL.Api.Controllers.v1` | `GameController` (anonymous quickplay, frozen) |
| `RPSSL.Api.Controllers.v2` | `AdminController`, `GamesController`, `LeaderboardController`, `PlayersController`, `UsersController` |
| `RPSSL.Api.Controllers.v2.Authentication` | `AuthController` (Keycloak user registration) |
| `RPSSL.Api.Hubs` | `GameHub` (SignalR), `SignalRGameNotifier` |
| `RPSSL.Api.Middlewares` | `GlobalErrorHandler`, `UserSyncMiddleware` |
| `RPSSL.Api.HostedServices` | `GameTimerSweeperService` |
| `RPSSL.Api.Filters` | `CustomValidationResponseFilter` |
| `RPSSL.Api.Infrastructure` | `CurrentUser`, `ApiUrlBuilder`, `ConnectionRegistry` — ASP.NET Core wrappers kept at the hosting boundary |

### RPSSL.Api.AppConfiguration
Keycloak JWT bearer auth and RPSSL authorization policy wiring. Keeps `Program.cs` clean.

---

## 3. Component Registry

Every interface in `RPSSL.Infrastructure/Abstractions/`, its implementation, DI lifetime, and purpose.

| Interface | Implementation | Lifetime | Purpose |
|-----------|---------------|----------|---------|
| `NpgsqlDataSource` | Npgsql connection pool | Singleton | Owns PostgreSQL pooled connections; created from `DbConfiguration:ConnectionString` |
| `IDbConnection` | `NpgsqlConnection` from `NpgsqlDataSource.CreateConnection()` | Scoped | One open DB connection per HTTP request or sweeper scope |
| `ICurrentUser` | `CurrentUser` | Scoped | Reads raw JWT claims from `HttpContext.User` (`sub`, `preferred_username`, `email`) |
| `ICurrentUserContext` | `CurrentUserContext` | Scoped | Read-only per-request user identity (UserId, UserGuid, Username, IsAuthenticated) |
| `ICurrentUserContextSetter` | `CurrentUserContext` | Scoped | Write-once setter; only injected by `UserSyncMiddleware` |
| `IUserSyncService` | `UserSyncService` | Scoped | Upserts user from Keycloak JWT into `users` table; called once per request via middleware |
| `IUserRepository` | `UserRepository` | Scoped | Dapper CRUD for `users` table |
| `IUserFacadeService` | `UserFacadeService` | Scoped | User-facing reads/writes; maps entities to `MeDto`, `PlayerDto` |
| `IAdminFacadeService` | `AdminFacadeService` | Scoped | Admin ban/suspend operations |
| `IPlayerRepository` | `PlayerRepository` | Scoped | Dapper CRUD for `players` table |
| `IPlayerStatsRepository` | `PlayerStatsRepository` | Scoped | Dapper CRUD for `player_stats` table |
| `IPlayerProfileService` | `PlayerProfileService` | Scoped | Player profile creation and deactivation |
| `IGameRepository` | `GameRepository` | Scoped | Dapper CRUD for `games` table |
| `IGameParticipantRepository` | `GameParticipantRepository` | Scoped | Dapper CRUD for `game_participants` table |
| `IRoundRepository` | `RoundRepository` | Scoped | Dapper CRUD for `rounds` table; expired-round sweeping |
| `IRoundMoveRepository` | `RoundMoveRepository` | Scoped | Dapper CRUD for `round_moves` table; enforces unique-move constraint |
| `ILeaderboardRepository` | `LeaderboardRepository` | Scoped | Upsert/reset leaderboard rows; reads `vw_leaderboard` |
| `ILeaderboardResetRepository` | `LeaderboardResetRepository` | Scoped | Audit trail for leaderboard resets |
| `IGameOrchestrator` | `GameOrchestrator` | Scoped | Creates games, advances rounds, resolves moves, aborts games |
| `IGamePersistenceService` | `GamePersistenceService` | Scoped | Atomic multi-table writes (round resolution, participant score update) |
| `IGameFacadeService` | `GameFacadeService` | Scoped | Full game lifecycle for controllers; maps entities → DTOs |
| `IGameProvider` | `GameProvider` | Scoped | v1 anonymous quickplay (legacy) |
| `IGameNotifier` | `SignalRGameNotifier` in API; `NullGameNotifier` fallback in Application-only hosts | Singleton | Broadcasts SignalR events to connected clients; API registration overrides the Application fallback |
| `IGameClock` | `SystemGameClock` | Singleton | Returns `DateTime.UtcNow`; mockable in tests |
| `ILeaderboardAdminService` | `LeaderboardAdminService` | Scoped | Admin leaderboard reset orchestration |
| `IRandomChoiceProvider` | `RandomChoiceProvider` | Singleton | Selects a random move (wraps `IRandomProvider`) |
| `IRandomProvider` | `DistributedRandomProvider` | HttpClient/Transient | Calls external random number service |
| `IAdvisoryLockService` | `PostgresAdvisoryLockService` | Scoped | PostgreSQL advisory locks to prevent concurrent round resolution |
| `IApiUrlBuilder` | `ApiUrlBuilder` | Scoped | Builds join URLs from `IHttpContextAccessor` |
| `IConnectionRegistry` | `ConnectionRegistry` | Singleton | Tracks SignalR connection → game/player memberships for disconnect handling |
| `IKeycloakAdminClient` | `KeycloakAdminClient` | HttpClient/Transient | Keycloak Admin REST API calls (user fetch, registration) |
| *(hosted service)* | `GameTimerSweeperService` | Singleton hosted service | Polls expired rounds and lobbies, then delegates to `IGameOrchestrator` |
| *(domain engine)* | `MoveProcessingEngine` | Singleton | Computes move-vs-move outcomes |
| *(domain engine)* | `RoundScoringEngine` | Singleton | Converts round outcomes to per-player points |

---

## 4. Request Lifecycle — `POST /v2/Games/pve`

A complete trace from wire to database and back:

```text
1. HTTPS request arrives
      │
2. GlobalErrorHandler middleware wraps the pipeline in try/catch
      │
3. Swagger + CORS middleware run via ConfigureApp()
      │
4. HTTPS redirection runs
      │
5. Keycloak JWT bearer middleware (UseRpsslAuthentication)
   validates the token; preserves raw JWT claim names; maps Keycloak roles
      │
6. UserSyncMiddleware
   ├─ checks HttpContext.User.Identity.IsAuthenticated and ICurrentUserContext.IsAuthenticated
   ├─ if authenticated but not set: calls IUserSyncService.SyncCurrentUserAsync
   │     └─ reads sub/username/email from JWT claims
   │        looks up users by external_id
   │        inserts or updates the row (Keycloak Admin API for new users)
   │        returns UserEntity
   └─ calls ICurrentUserContextSetter.Set(user) — scoped, lives for this request
      │
7. GamesController.StartPve()
   └─ calls IGameFacadeService.StartPveAsync(cancellationToken)
      │
8. GameFacadeService
   ├─ checks player suspension via IPlayerRepository.GetByUserIdAsync
   └─ calls IGameOrchestrator.StartGameAsync(playerId, GameMode.Pve, expectedPlayers: 2)
      │
9. GameOrchestrator (inside transaction)
   ├─ acquires per-player advisory lock via IAdvisoryLockService
   ├─ enforces one-active-game rule via IGameParticipantRepository.GetActiveGameForPlayerAsync
   ├─ creates GameEntity (status=Active, no lobby needed for PVE)
   ├─ inserts via IGameRepository.CreateAsync
   ├─ inserts human participant via IGameParticipantRepository.AddAsync
   ├─ inserts COMPUTER participant (player_id=1) via IGameParticipantRepository.AddAsync
   └─ commits game + participant rows
      │
10. GameOrchestrator creates round 1 via IRoundRepository.CreateAsync
    and broadcasts GameStarted + RoundStarted through IGameNotifier
      │
11. GameFacadeService maps GameEntity → GameDto
      │
12. GamesController returns 200 OK with GameDto
```

---

## 5. Key Design Patterns

### Result\<T\> and Domain Exception Boundaries

The legacy v1 quickplay path still uses `Result<T>` response wrappers:

```csharp
Result<T>.Success(value)   // IsSuccess=true, Value=data
Result<T>.Failure("msg")   // IsSuccess=false, ErrorMessage set
```

The v2 lifecycle path returns DTOs directly from facades and throws typed domain exceptions (`ConflictException`, `ActiveGameConflictException`, `ForbiddenException`, `NotFoundException`, `PlayerSuspendedException`) for structured HTTP errors. `GlobalErrorHandler` is the single mapping point for those exceptions.

Controllers for the legacy path map results to HTTP status codes:

```csharp
if (!result.IsSuccess) return BadRequest(result.ErrorMessage);
return Ok(result.Value);
```

### Facade Pattern

Controller-facing endpoints should use facade interfaces. Entity-to-DTO mapping and multi-service orchestration live in facades:

- `IUserFacadeService` — user and player identity reads/writes
- `IGameFacadeService` — full game lifecycle
- `IAdminFacadeService` — ban and suspend operations

Current exception: `LeaderboardController` still injects `ILeaderboardRepository` and `ILeaderboardAdminService` directly while mapping `LeaderboardEntryDto` projections to `LeaderboardEntryResponseDto`. New controller work should not copy that pattern; move leaderboard reads behind a facade before adding more leaderboard actions.

### Once-Per-Request User Sync

`UserSyncMiddleware` runs after JWT validation and calls `IUserSyncService.SyncCurrentUserAsync` exactly once per request. The result is stored in the scoped `ICurrentUserContext`. Services read from the context — they never call the sync service directly.

### MockSetup Testing Pattern

All unit tests use a `private class MockSetup` inner class that owns all Moq mocks and creates the SUT via a `Sut()` method. Each test creates a fresh `MockSetup` — no shared state. See [AGENTS.md](../rpssl-api/RPSSL/AGENTS.md) for the canonical example.

---

*See also: [ADR index](adr/README.md) for the "why" behind each of these patterns.*
