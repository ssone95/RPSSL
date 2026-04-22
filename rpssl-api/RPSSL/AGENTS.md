# AGENTS.md — RPSSL Codebase Guide

> 📚 **Full documentation**: [`docs/INDEX.md`](../../docs/INDEX.md) or [`docs/index.html`](../../docs/index.html)
> 
> Living-document policy: see [`docs/DOCUMENTATION_PLAN.md § Appendix B`](../../docs/DOCUMENTATION_PLAN.md) — update the relevant doc whenever the corresponding code surface changes.

## Architecture Overview

Five-layer .NET 10 solution (Rock-Paper-Scissors-Spock-Lizard API):

```
RPSSL.Api                   → HTTP controllers, middleware, Swagger (versioned: v1, v2)
RPSSL.Api.AppConfiguration  → Keycloak JWT auth + RPSSL authorization policies wiring
RPSSL.Application           → All service implementations, repositories (Dapper/Npgsql), external HTTP clients
RPSSL.Core                  → Pure domain: game rules, Result<T> pattern, entities, enums
RPSSL.Infrastructure        → Shared contracts (interfaces + request/response models) consumed by both Api and Application
```

**Key architectural rule:** `RPSSL.Infrastructure` holds interfaces and transport models only — it is the shared contract layer. `RPSSL.Application` contains **all service implementations** (every new service goes here). `RPSSL.Core` has zero external dependencies (pure domain logic).

> 📐 Full layer diagram, component registry, and request lifecycle trace: [`docs/ARCHITECTURE.md`](../../docs/ARCHITECTURE.md) · [interactive diagram](../../docs/diagrams/architecture-layers.html)
> 
> 🔑 ADR references: [ADR-0001 Five-layer structure](../../docs/adr/ADR-0001-five-layer-solution-structure.md) · [ADR-0008 Facade pattern](../../docs/adr/ADR-0008-facade-pattern-at-controller-boundary.md)

## Data Flow: Playing a Round

`GameController (v1)` → `IGameProvider.PlayRoundSimpleAsync` → `RandomChoiceProvider` → `DistributedRandomProvider` (HTTP GET `/random`) → `MoveProcessingEngine.PlayMove(PlayerMovePair)` → returns `RoundResult` → mapped to `"win"/"lose"/"tie"` string in response.

Move win rules live in `MoveProcessingEngine._winningMoves` dictionary (`src/RPSSL.Core/Game/Rules/MoveProcessingEngine.cs`).

> 🎲 Game rules and win matrix: [`docs/GAME_RULES.md`](../../docs/GAME_RULES.md) · [interactive matrix](../../docs/diagrams/move-matrix.html)

## Authentication & Authorization

- **Keycloak** JWT bearer auth; realm `rpsls`, audience `rpsls-api`.
- Keycloak roles from `realm_access.roles` are mapped to `ClaimTypes.Role` at token validation time via `KeycloakClaimsHelper`.
- **`MapInboundClaims = false`** is set on `JwtBearerOptions` — all JWT claim names are stored as-is on the `ClaimsPrincipal` (raw `"sub"`, `"email"`, `"preferred_username"` — never `ClaimTypes.*` URNs). Any code that reads JWT claims must use raw names.
- Use `[Authorize(Policy = RpsslPolicies.RequireUser)]` or `RpsslPolicies.RequireAdmin` — never reference role strings directly.
- Config section: `Keycloak` in `appsettings.json`.
- **User sync happens once per request via `UserSyncMiddleware`** (runs after `UseRpsslAuthentication`). Services inject `ICurrentUserContext` (read-only: `UserId`, `UserGuid`, `Username`, `IsAuthenticated`) — never call `IUserSyncService` directly in services. `ICurrentUserContextSetter` is only injected by the middleware.

> 🔐 Keycloak setup and token acquisition: [`docs/DEVELOPER_GUIDE.md §3`](../../docs/DEVELOPER_GUIDE.md) · [`docs/DEPLOYMENT.md §2`](../../docs/DEPLOYMENT.md)
> 
> 🔑 ADR references: [ADR-0004 Keycloak](../../docs/adr/ADR-0004-keycloak-for-authentication.md) · [ADR-0006 Once-per-request sync](../../docs/adr/ADR-0006-once-per-request-user-sync.md) · [ADR-0012 MapInboundClaims = false](../../docs/adr/ADR-0012-map-inbound-claims-false.md)

## Result Pattern

Services return `Result<T>` (never throw for business errors):
```csharp
Result<T>.Success(value)   // IsSuccess = true, Value = data
Result<T>.Failure("msg")   // IsSuccess = false, ErrorMessage set
```
Controllers check `result.IsSuccess` and return appropriate status codes. Do not change this pattern to exceptions.

> 🔑 ADR: [ADR-0002 Result pattern over exceptions](../../docs/adr/ADR-0002-result-pattern-over-exceptions.md)

## Service Implementation Pattern

When adding a new service:
1. **Define the interface** in `RPSSL.Infrastructure/Abstractions/` (e.g., `IFooService.cs`).
2. **Implement it** in `RPSSL.Application/Services/` (e.g., `FooService.cs`).
3. **Register it** in `RPSSL.Application/DependencyInjection.cs` inside the existing `extension(IServiceCollection services)` block.

Never place service implementations outside `RPSSL.Application`. Never place interfaces outside `RPSSL.Infrastructure`.

> 🛠️ Full new-feature checklist with example: [`docs/DEVELOPER_GUIDE.md §7`](../../docs/DEVELOPER_GUIDE.md)

## DTOs

All response DTOs live in **`RPSSL.Core/DTOs/`** (zero dependencies — pure records). No `*V2` suffix in any DTO, class, or namespace name. Request models and their FluentValidation validators live in `RPSSL.Infrastructure/Models/` (they depend on FluentValidation). Controllers never import or instantiate `*Entity` types.

> 🔑 ADR: [ADR-0010 No V2 suffix in any code artifact](../../docs/adr/ADR-0010-no-v2-suffix-in-code-artifacts.md)

## Controller-Facing Facade Pattern

Controllers must never touch entities. Entity-to-DTO mapping and multi-repo orchestration live in **facade services** (Application layer):

- **`IUserFacadeService`** (`RPSSL.Infrastructure/Abstractions/Users/`) — user/player identity reads and writes; returns `MeDto`, `PlayerDto`, or `Task`.
- **`IGameFacadeService`** (`RPSSL.Infrastructure/Abstractions/Game/`) — full game lifecycle; returns `GameDto`, `LobbyDto`, `JoinResultDto`, `GameStateDto`. Injects `IApiUrlBuilder` to build join URLs.
- **`IAdminFacadeService`** (`RPSSL.Infrastructure/Abstractions/Users/`) — admin ban/suspend operations; returns `Task`.
- **`IApiUrlBuilder`** (`RPSSL.Infrastructure/Abstractions/Common/`) — builds join URLs; implemented by `ApiUrlBuilder` in `RPSSL.Api/Infrastructure/` (wraps `IHttpContextAccessor`, same exception rule as `CurrentUser`).

Lower-level services (`IGameOrchestrator`, `IUserSyncService`, repositories, etc.) continue to return entities for internal service-to-service communication. The facade is the boundary where entities are mapped to DTOs.

> 📐 Full component registry (every interface → implementation → lifetime): [`docs/ARCHITECTURE.md §3`](../../docs/ARCHITECTURE.md)
> 
> 🔑 ADR: [ADR-0008 Facade pattern at controller boundary](../../docs/adr/ADR-0008-facade-pattern-at-controller-boundary.md)

Each project has a `DependencyInjection.cs` using C# 14 **extension blocks** (`extension(IServiceCollection services) { ... }`). Add new services inside the appropriate extension block — not as standalone extension methods.

## External Dependency

`DistributedRandomProvider` calls an external HTTP endpoint (`DistributedRandom:BaseUrl` config key + route `random`). In tests this must be mocked via `IRandomProvider` or `IRandomChoiceProvider`.

> ⚙️ All config keys and their consequences: [`docs/DEVELOPER_GUIDE.md §4`](../../docs/DEVELOPER_GUIDE.md)

## Database

- PostgreSQL via **Dapper** (raw SQL, no EF Core). Connection registered as `IDbConnection` singleton (`NpgsqlConnection`).
- Repositories in `src/RPSSL.Application/Data/Database/Repositories/`. SQL init scripts: `scripts/sql_scripts/DB_INIT_PG.sql`.
- Docker SQL Server command (for local dev reference): `docs/Docker_Commands.md`.

> 🗄️ Full table reference, indexes, views, enum mappings: [`docs/DATABASE.md`](../../docs/DATABASE.md) · [interactive ER diagram](../../docs/diagrams/er-diagram.html)
> 
> 🔑 ADR references: [ADR-0003 Dapper over EF Core](../../docs/adr/ADR-0003-dapper-over-ef-core.md) · [ADR-0005 Int PK + UUID external ID](../../docs/adr/ADR-0005-int-pk-plus-uuid-external-id.md)

## Developer Commands

```bash
# Build
dotnet build RPSSL.slnx

# Run all tests
dotnet test RPSSL.slnx

# Run tests with coverage + generate HTML report
./scripts/run_coverage.sh

# Run API
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj

# Capture Swagger snapshot (requires running API)
./scripts/capture-swagger.sh
```

API versioning uses URL segment: `/v1/game/...`, `/v2/...`. Default version is v2.

> 🚀 Local environment setup step-by-step: [`docs/DEVELOPER_GUIDE.md §2`](../../docs/DEVELOPER_GUIDE.md)
> 
> 📡 Full API reference: [`docs/api/API_REFERENCE.md`](../../docs/api/API_REFERENCE.md) · [interactive endpoint table](../../docs/diagrams/api-overview.html)
> 
> ⚡ SignalR hub integration: [`docs/api/SIGNALR_GUIDE.md`](../../docs/api/SIGNALR_GUIDE.md) · [sequence diagrams](../../docs/diagrams/signalr-flow.html)

## Testing Conventions (Mandatory)

All tests use **MSTest + Moq** with a strict `MockSetup` inner-class pattern:

1. Each test class has a `private class MockSetup` that owns all mocks and creates the SUT via a `Sut()` method.
2. Each test creates a **fresh `MockSetup` instance** in its Arrange section — no shared/static state, no `[TestInitialize]`.
3. All `.Setup(...)` calls are in named builder methods on `MockSetup` returning `this` (fluent). Test bodies call builders only.
4. See `docs/TEST_PLAN.md` for the canonical example and full rules.

Reference test: `tests/RPSSL.Application.Tests/Services/Game/GameProviderTests.cs`.

> 🔑 ADR: [ADR-0009 Testcontainers for repository integration tests](../../docs/adr/ADR-0009-testcontainers-for-repository-tests.md)
