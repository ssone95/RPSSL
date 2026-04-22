# RPSSL — GitHub Copilot Instructions

Rock-Paper-Scissors-Spock-Lizard: a full-stack application with a .NET 10 backend API and a React/TypeScript frontend.

**Before working in any sub-project, read its AGENTS.md first:**

| Area | AGENTS.md | Key docs |
|------|-----------|----------|
| Monorepo root | [`AGENTS.md`](../AGENTS.md) | [`docs/INDEX.md`](../docs/INDEX.md) |
| .NET 10 API | [`rpssl-api/RPSSL/AGENTS.md`](../rpssl-api/RPSSL/AGENTS.md) | [`docs/ARCHITECTURE.md`](../docs/ARCHITECTURE.md) · [`docs/api/API_REFERENCE.md`](../docs/api/API_REFERENCE.md) |
| React/TS UI | [`rpssl-ui/AGENTS.md`](../rpssl-ui/AGENTS.md) | [`docs/UI_PLAN.md`](../docs/UI_PLAN.md) · [`docs/api/SIGNALR_GUIDE.md`](../docs/api/SIGNALR_GUIDE.md) |

---

## Repository Layout

```
rpssl-api/RPSSL/   .NET 10 backend (5-layer solution)
rpssl-ui/          React 19 + TypeScript + Vite + Tailwind v4 SPA
docs/              Shared documentation (authoritative source of truth)
Docker/            Keycloak realm config + PostgreSQL volumes
docker-compose.yml Starts PostgreSQL (5432) + Keycloak (8080)
```

## Starting the Stack

```bash
# 1. Infrastructure
docker compose up -d

# 2. API  (from rpssl-api/RPSSL/)
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj

# 3. UI  (from rpssl-ui/)
npm run dev
```

---

## API — Non-Negotiable Rules

### Architecture (5 layers, strict dependency direction)

```
RPSSL.Api → RPSSL.Application → RPSSL.Infrastructure → RPSSL.Core
```

- **Interfaces** belong in `RPSSL.Infrastructure/Abstractions/`. Never elsewhere.
- **Implementations** belong in `RPSSL.Application/Services/`. Never elsewhere.
- **Response DTOs** belong in `RPSSL.Core/DTOs/` (pure records, zero dependencies).
- **Request models + validators** belong in `RPSSL.Infrastructure/Models/`.
- **DI registration** goes inside the C# 14 `extension(IServiceCollection services)` block in each project's `DependencyInjection.cs`.

### Adding a new service (required steps in order)

1. Define interface in `RPSSL.Infrastructure/Abstractions/`.
2. Implement it in `RPSSL.Application/Services/`.
3. Register it in `RPSSL.Application/DependencyInjection.cs`.

### Controller rules

- Controllers only inject **facade interfaces** (`IGameFacadeService`, `IUserFacadeService`, `IAdminFacadeService`).
- Controllers **never** import `*Entity` types or call lower-level services directly.
- Controllers **never** instantiate services with `new`.
- User identity comes from `ICurrentUserContext` (populated once per request by `UserSyncMiddleware`). Never call `IUserSyncService` in a service.

### Result pattern

Services return `Result<T>` — never throw for business errors:

```csharp
Result<T>.Success(value)   // IsSuccess = true
Result<T>.Failure("msg")   // IsSuccess = false, ErrorMessage set
```

### Naming

- **No `*V2` suffix** in any class, DTO, namespace, or file name.
- Enum wire format is PascalCase string (`"Rock"`, `"Paper"`, …).

### Database

- PostgreSQL via **Dapper** (raw SQL). No EF Core.
- Repositories live in `src/RPSSL.Application/Data/Database/Repositories/`.
- Every table has an `int id` (internal PK) and a `uuid guid` (external-facing). Never expose `int` IDs on the wire.

### API versioning

- `/v1/` — **frozen**, anonymous quickplay only. Do not add endpoints here.
- `/v2/` — active, full authenticated surface. All new work goes here.

### Testing

MSTest + Moq with a mandatory `MockSetup` inner-class pattern:

```csharp
private class MockSetup {
    // owns all mocks, creates SUT via Sut() method
}
// Each test creates a fresh MockSetup — no [TestInitialize], no shared state
```

See `tests/RPSSL.Application.Tests/Services/Game/GameProviderTests.cs` for the canonical example.

```bash
dotnet build RPSSL.slnx
dotnet test RPSSL.slnx
./scripts/run_coverage.sh   # HTML coverage report
```

---

## UI — Non-Negotiable Rules

### Stack

React 19 · TypeScript strict · Vite · Tailwind CSS **v4** · react-oidc-context · React Router v7 · `@microsoft/signalr`

> Tailwind v4 has no `tailwind.config.js`. Use CSS `@theme` directives.

### Auth & API access

- **Always use `useCurrentUser()`** — never call `useAuth()` directly in components.
- **Always use `useApi()`** — never instantiate `ApiClient` directly.
- Wrap protected routes with `<RequireAuth>`.

### Conventions

| Rule | Detail |
|------|--------|
| TypeScript strict | No `any` except clearly-marked SignalR payload interop |
| No comments | Names carry meaning; no JSDoc |
| Wire IDs | GUIDs only — never store, display, or transmit `int` IDs |
| UI components | Tailwind v4 custom components only — no shadcn, no HeadlessUI |
| State | React Context + hooks only — no Redux, Zustand, TanStack Query |
| i18n | All user-facing strings via `react-i18next` `t()` |
| Layout | Mobile-first (works at 360 px through desktop) |
| SignalR reconnect | `withAutomaticReconnect()`; call `GET /v2/games/{guid}/state` to rehydrate |

### Move identifiers

`MoveId` values are PascalCase strings: `'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'` — these match the v2 API wire format exactly.

```bash
npm run dev      # http://localhost:5173
npm run build    # tsc -b && vite build
npm run lint
```

---

## Cross-Cutting

- **Auth**: Keycloak, realm `rpsls`. JWT bearer tokens. Roles: `rpsls-user`, `rpsls-admin`.
- **Documentation**: All reference docs live in `docs/`. Update the relevant doc when the corresponding code changes. See [`docs/INDEX.md`](../docs/INDEX.md) for the full map.
- **Schema changes**: Update `docs/DATABASE.md` and add a migration SQL script. Do not modify existing columns if avoidable.
- **New ADRs**: Add to `docs/adr/` using the `ADR-NNNN-short-title.md` naming scheme; add a row to `docs/adr/README.md` and `docs/INDEX.md`.


## IMPORTANT NON-NEGOTIABLE RULE: When in doubt about where to document a change or how to coordinate between API and UI, ALWAYS communicate with the user and ASK clarifying questions before proceeding.
## NEVER RUN GIT OPERATIONS (MERGE, REBASE, CHERRY-PICK, ETC.) WITHOUT FIRST CHECKING WITH THE USER. ALWAYS ASK IF YOU'RE NOT 100% SURE ABOUT THE GIT WORKFLOW.
## If it's necessary to make a breaking change - first ask the user to clarify the rationale and implications, then document it clearly in the API reference and communicate it to the frontend team. Do not proceed with any breaking change without explicit confirmation from the user. After that - we can only continue on a new branch with the breaking changes, never on main.
## NEVER MAKE ASSUMPTIONS ABOUT THE USER'S INTENT OR THE CONTEXT OF A CHANGE. WHEN IN DOUBT, ASK QUESTIONS AND CLARIFY BEFORE PROCEEDING WITH ANY CODE OR DOCUMENTATION CHANGES.