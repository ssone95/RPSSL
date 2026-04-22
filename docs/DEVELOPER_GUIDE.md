# Developer Guide — RPSSL

> **Navigation**: [Index](INDEX.md) · [Architecture](ARCHITECTURE.md) · [Database](DATABASE.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [Game Rules](GAME_RULES.md) · [Deployment](DEPLOYMENT.md)

---

## 1. Prerequisites

| Tool | Required version | Verification command | Notes |
|------|------------------|----------------------|-------|
| .NET SDK | 10.0+ | `dotnet --version` | Backend projects target `net10.0` |
| Node.js | 24+ | `node --version` | UI uses Node 24; prefer `nvm` |
| Docker Desktop | Recent with Compose v2 | `docker compose version` | Runs PostgreSQL, Keycloak, API, and UI containers |
| `jq` | Any recent | `jq --version` | Used by `scripts/capture-swagger.sh` |
| `curl` | Any recent | `curl --version` | Used for token and health checks |

**Tested on**: macOS (Apple Silicon and Intel). Linux is expected to work. Windows requires WSL2 or Git Bash for shell scripts.

A REST client that can set arbitrary headers is needed for manual API testing (curl, Bruno, Postman, Insomnia).

---

## 2. Local Environment Setup

### Step 1 — Start infrastructure services

From the repository root (the folder containing `docker-compose.yml`):

```bash
docker compose up -d
```

This starts two containers:
- `rpsls-postgres` on port **5432** — PostgreSQL 16. The DB init script (`DB_INIT_PG.sql`) is auto-applied on first start.
- `rpsls-keycloak` on port **8080** — Keycloak in dev mode. The `rpsls` realm is auto-imported from `Docker/keycloak/realms/rpsls-realm.json`.

### Step 2 — Wait for Keycloak to be ready

Keycloak takes ~30–60 seconds on first start. The compose healthcheck probes the **management port 9000** (not 8080) using bash builtins — the Keycloak image does not include `curl`. Poll via Docker:

```bash
# Poll until healthy
until docker inspect rpsls-keycloak --format '{{.State.Health.Status}}' 2>/dev/null | grep -q healthy; do
  echo "Waiting for Keycloak..."; sleep 5
done
echo "Keycloak ready"
```

Once Keycloak is healthy, the `keycloak-config` one-shot container runs automatically and patches `sslRequired=none` on the `rpsls` realm (required for plain-HTTP OIDC discovery in dev).

### Step 3 — Run the API

```bash
cd rpssl-api/RPSSL
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj
```

The default `http` launch profile starts the API on **`http://localhost:5144`**. The `https` profile uses **`https://localhost:7164`** plus `http://localhost:5144`.

### Step 4 — Explore Swagger UI

Open `http://localhost:5144/swagger` in a browser. You will see two API groups: **v1** (anonymous quickplay) and **v2** (full authenticated surface).

### Step 5 — Start the UI (optional)

The React SPA runs independently of the API.

```bash
cd rpssl-ui
cp .env.local.example .env.local   # one-time setup
npm install                         # if node_modules absent
npm run dev
```

The UI is served at **`http://localhost:5173`**. `.env.local` is gitignored — edit values there to point at a different API or Keycloak. See [UI_PLAN.md §0](UI_PLAN.md) and [ADR-0011](adr/ADR-0011-build-time-env-config.md) for the environment configuration strategy.

> **401 → login redirect**: if the user's token expires or is absent, `useApi()` automatically redirects to `/login` via `setTokenExpiredCallback`.

---

## 3. Keycloak Configuration

### Realm

The `rpsls` realm is auto-imported on container first start from `Docker/keycloak/realms/rpsls-realm.json`. It contains:

- **Clients**:
  - `rpsls-ui` — public client, PKCE flow. Used by the frontend and for local dev token acquisition.
  - `rpsls-api` — confidential bearer-only client. The API validates tokens against this audience.
  - `rpsls-api-admin` — service account client. Used by `UserSyncService` to call the Keycloak Admin REST API for user provisioning.
- **Roles**: `rpsls-user` (gameplay access), `rpsls-admin` (ban/suspend/leaderboard-reset).
- **Users**: None seeded — users self-register via `POST /api/v2/Auth/register` or the Keycloak console.

### Getting a dev token (password grant)

The dev realm has the password grant enabled on `rpsls-ui`. Use it for local testing:

```bash
curl -s -X POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token \
  -d "grant_type=password" \
  -d "client_id=rpsls-ui" \
  -d "username=YOUR_USERNAME" \
  -d "password=YOUR_PASSWORD" \
  | jq -r .access_token
```

Copy the token and add `Authorization: Bearer <token>` to your API requests.

### JWT claim names — why raw names are used

.NET's JWT bearer middleware remaps claim names by default (`"sub"` → `ClaimTypes.NameIdentifier`, `"email"` → `ClaimTypes.Email`, etc.). RPSSL sets **`MapInboundClaims = false`** on `JwtBearerOptions` so that all claims are accessible by exactly the name they appear in the JWT. This means:

- Read `sub` as `"sub"` — **not** `ClaimTypes.NameIdentifier`.
- Read `email` as `"email"` — **not** `ClaimTypes.Email`.
- Read `preferred_username` as `"preferred_username"`.

If you add code that reads JWT claims, always use the raw JWT claim name. See [ADR-0012](adr/ADR-0012-map-inbound-claims-false.md) for the full rationale.

### Admin console

`http://localhost:8080` — login with **admin / admin**. Here you can create users, assign roles, inspect tokens, and export realm changes.

### Exporting realm changes

After making changes in the Keycloak admin console, export back to JSON:

```bash
docker exec rpsls-keycloak \
  /opt/keycloak/bin/kc.sh export \
  --file /opt/keycloak/data/import/rpsls-realm.json \
  --realm rpsls
```

Then copy the file back to `Docker/keycloak/realms/rpsls-realm.json` in the repository.

---

## 4. Configuration Reference

All settings are in `src/RPSSL.Api/appsettings.json` (base) and `appsettings.Development.json` (local overrides). Environment variable overrides follow the standard ASP.NET Core convention: `Section__Key` (double underscore).

| Key | Type | Default (base) | Dev override | Consequence if missing |
|-----|------|---------------|--------------|----------------------|
| `Logging:LogLevel:Default` | string | `"Information"` | — | Reduced log verbosity |
| `Cors:PolicyName` | string | `"AllowAll"` | — | CORS policy not applied |
| `Cors:AllowedOrigins` | string[] | `["http://localhost:5173", "http://localhost:3000"]` | — | Specific origins required — wildcard (`*`) is incompatible with `AllowCredentials()`, which SignalR needs |
| `Keycloak:Authority` | string | `http://localhost:8080/realms/rpsls` | — | JWT validation fails → 401 on all authenticated endpoints |
| `Keycloak:Audience` | string | `"rpsls-api"` | — | Token audience check fails |
| `Keycloak:RequireHttpsMetadata` | bool | `false` | — | Keycloak metadata over HTTP allowed |
| `Keycloak:ClockSkewSeconds` | int | `30` | — | Token expiry tolerance |
| `Keycloak:AdminClientId` | string | `"rpsls-api-admin"` | — | Keycloak Admin API calls fail → user sync broken |
| `Keycloak:AdminClientSecret` | string | `""` | `"rpsls-admin-secret-dev"` | Admin API auth fails → registration broken |
| `Keycloak:AdminBaseUrl` | string | `http://localhost:8080` | — | Admin HTTP client mis-targeted |
| `DbConfiguration:ConnectionString` | string | *(not in base)* | `Host=localhost;Port=5432;Database=rpsls;Username=rpsls;Password=rpsls_password` | App crashes on startup — DB connection required |
| `DistributedRandom:BaseUrl` | string | *(not in base)* | `https://codechallenge.boohma.com` | v1 `/play` endpoint fails; PVE computer moves fail |
| `Game:LobbyTimeoutSeconds` | int | `120` | — | PVP/Multiplayer lobbies never auto-close |
| `Game:RoundTimeoutSeconds` | int | `10` | — | Rounds never auto-resolve on timer |
| `Game:DefaultTotalRounds` | int | `5` | — | Games default to 5 rounds |
| `Game:TimerSweeperIntervalMs` | int | `1000` | — | Sweeper tick frequency |
| `Game:TimerSweeperParallelism` | int | `8` | — | Max concurrent sweep tasks |
| `AllowedHosts` | string | `"*"` | — | Host filtering |

---

## 5. Build, Test, and Coverage

### Build

```bash
cd rpssl-api/RPSSL
dotnet build RPSSL.slnx
```

### Run all tests

```bash
dotnet test RPSSL.slnx
```

Expected result: **198 tests pass** across four assemblies.

### Test assemblies

| Assembly | Count | Covers |
|----------|-------|--------|
| `RPSSL.Core.Tests` | 83 | `MoveProcessingEngine`, `RoundScoringEngine`, `Result<T>`, domain enums |
| `RPSSL.Api.AppConfiguration.Tests` | 5 | Keycloak claims helper, policy wiring |
| `RPSSL.Api.Tests` | 34 | Controller integration tests using `WebApplicationFactory`; all v2 controllers |
| `RPSSL.Application.Tests` | 76 | Service unit tests (MockSetup pattern) + repository integration tests (Testcontainers) |

### Coverage report

```bash
./scripts/run_coverage.sh
# Opens coverage-report/index.html
```

Requires `dotnet-reportgenerator-globaltool` and `coverlet`. The script runs tests with coverage collection and generates an HTML report.

### Capture Swagger snapshot

After any API surface change, refresh the snapshot:

```bash
# Requires API running; override the default if using launchSettings ports
RPSSL_API_URL=http://localhost:5144 ./scripts/capture-swagger.sh
# Writes docs/api/swagger-snapshot.json
```

The capture script's default base URL is `https://localhost:5001`; pass `RPSSL_API_URL=http://localhost:5144` for the checked-in launch profile or Docker Compose API port.

---

## 6. Code Conventions

### Result\<T\> and error boundaries

The legacy v1 quickplay path uses `Result<T>` wrappers:

```csharp
return Result<GameDto>.Success(dto);
return Result<GameDto>.Failure("game_not_found");
```

The v2 lifecycle path returns DTOs from facade services and uses typed domain exceptions for HTTP errors. `GlobalErrorHandler` maps `ConflictException`, `ActiveGameConflictException`, `ForbiddenException`, `NotFoundException`, and `PlayerSuspendedException` to structured responses. New code should follow the convention already used by the surface it is extending.

### Facade pattern

New controllers and actions inject only facade interfaces (`IGameFacadeService`, `IUserFacadeService`, `IAdminFacadeService`, or a new feature facade). Entities never appear in controller code. All entity-to-DTO mapping lives in facade implementations. `LeaderboardController` is the current exception and should not be used as the pattern for new work.

### DI extension blocks (C# 14)

Each project has a `DependencyInjection.cs` using C# 14 extension blocks:

```csharp
public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public void AddApplicationServices(IConfiguration configuration) { ... }
        private IServiceCollection ConfigureGameServices() { ... }
    }
}
```

Add new services inside the existing extension block — not as standalone extension methods.

### No `*V2` naming

API versioning uses URL segments (`/v1/`, `/v2/`). Class names, file names, namespaces, and DTO names are version-neutral. A `GameDto` is a `GameDto`, not `GameV2Dto`.

### No XML doc comments or inline comments

Code is self-documenting through naming. No `///`, `//`, or `/* */` in C# source files. No `--` comments in SQL files.

### Authorization policies

Always use `[Authorize(Policy = RpsslPolicies.RequireUser)]` or `RpsslPolicies.RequireAdmin` — never reference role strings directly in controllers.

---

## 7. Adding a New Feature — Checklist

Example: adding `POST /v2/Players/me/avatar`.

1. **DTO** — define the response record in `RPSSL.Core/DTOs/Players/`:

   ```csharp
   public record AvatarDto(string Url, DateTime UpdatedAt);
   ```

2. **Request model + validator** — in `RPSSL.Infrastructure/Models/Players/`:

   ```csharp
   public record SetAvatarRequest(string Url);
   ```

   Add a matching `AbstractValidator<SetAvatarRequest>` in the same folder.

3. **Interface** — in `RPSSL.Infrastructure/Abstractions/Players/`:

   ```csharp
   public interface IAvatarFacadeService
   {
       Task<AvatarDto> SetAvatarAsync(string url, CancellationToken ct);
   }
   ```

4. **Implementation** — in `RPSSL.Application/Services/Players/`:

   ```csharp
   public class AvatarFacadeService(ICurrentUserContext currentUser, IPlayerRepository repo) : IAvatarFacadeService { ... }
   ```

5. **Register** — in `RPSSL.Application/DependencyInjection.cs` inside `ConfigureGameServices()`:

   ```csharp
   services.AddScoped<IAvatarFacadeService, AvatarFacadeService>();
   ```

6. **Controller action** — in `RPSSL.Api/Controllers/v2/PlayersController.cs`:

   ```csharp
   [HttpPost("me/avatar")]
   public async Task<IActionResult> SetAvatar([FromBody] SetAvatarRequest request, CancellationToken ct)
       => Ok(await avatarFacade.SetAvatarAsync(request.Url, ct));
   ```

7. **Tests**:
   - Unit test with `MockSetup` pattern in `RPSSL.Application.Tests/Services/`.
   - Controller integration test in `RPSSL.Api.Tests/Controllers/`.
   - Repository integration test with Testcontainers in `RPSSL.Application.Tests/Repositories/` if a new table or query is involved.

---

## 8. Database Migrations

There is no EF Core — only raw SQL. Migration workflow:

1. Add a new numbered script to `rpssl-api/RPSSL/scripts/sql_scripts/` (e.g. `02-add-avatar.sql`).
2. Document the change in `docs/DATABASE.md` and `docs/DB_SCHEMA_PLAN.md`.
3. Apply locally:

   ```bash
   # For a fresh environment: restart the postgres container
   docker compose down -v && docker compose up -d

   # For an existing environment: run the script manually
   docker exec -i rpsls-postgres psql -U rpsls -d rpsls < rpssl-api/RPSSL/scripts/sql_scripts/02-add-avatar.sql
   ```

The `01-init.sql` script (`DB_INIT_PG.sql`) is mounted as a Docker entrypoint and only runs on the very first container start (when the data directory is empty).

---

## 9. Troubleshooting

### `500` on any v2 endpoint — "Response status code does not indicate success: 401" in logs

**What it means**: `UserSyncMiddleware` → `UserSyncService` → `KeycloakAdminClient.GetServiceAccountTokenAsync` — the token request to Keycloak returned 401. The `rpsls-api-admin` client secret in `appsettings.Development.json` does not match the secret stored in the live Keycloak H2 database.

**Why it happens**: The Keycloak realm JSON (`Docker/keycloak/realms/rpsls-realm.json`) is imported **only once**, when `./Docker/keycloak/data/` is empty. If you ran `docker compose up` before the secret `"rpsls-admin-secret-dev"` was set in the JSON, Keycloak generated its own secret and the import was never re-applied.

**Verify**:
```bash
curl -s -o /dev/null -w "%{http_code}" \
  -X POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token \
  -d "grant_type=client_credentials" \
  -d "client_id=rpsls-api-admin" \
  -d "client_secret=rpsls-admin-secret-dev"
# 401 → secret mismatch (fix below); 200 → secret is fine, look elsewhere
```

**Fix** — wipe the Keycloak volume and restart (from the repo root):
```bash
docker compose down -v
docker compose up -d
```
After Keycloak is healthy, re-create any test users. See [DEPLOYMENT.md §6](DEPLOYMENT.md) for the inline (no-wipe) alternative.

---

### `401` on API requests — "sub claim missing from token"

**What it means**: `CurrentUser.Sub` threw because `User.FindFirstValue("sub")` returned null.

**Cause**: `MapInboundClaims = false` was not set on `JwtBearerOptions`, so .NET renamed the `"sub"` claim to `ClaimTypes.NameIdentifier`. This is already fixed — if you see it, check that `options.MapInboundClaims = false` is present in `RPSSL.Api.AppConfiguration/DependencyInjection.cs`. See [ADR-0012](adr/ADR-0012-map-inbound-claims-false.md).

---

### `500` on any v2 endpoint — `GetUserAsync` receives 403 from Keycloak Admin API

**What it means**: `UserSyncMiddleware` → `UserSyncService` → `KeycloakAdminClient.GetUserAsync` — the service-account token request succeeds but the subsequent `GET /admin/realms/rpsls/users/{guid}` returns `403 Forbidden`. The `rpsls-api-admin` service account is missing the `view-users` role from the `realm-management` client.

**Why it happens**: Keycloak realm exports do not include service account users or their role assignments by default. If Keycloak was first started before the `service-account-rpsls-api-admin` user entry (with `clientRoles`) was present in the realm JSON, the service account is created but granted no roles.

**Current behaviour**: `GetUserAsync` returns `null` on 403 and user sync falls back to JWT claims — so requests succeed in degraded mode. If you still see a throw, the code fix has not been applied.

**Fix — persistent (recommended)**: The `service-account-rpsls-api-admin` entry with `view-users` is already present in `Docker/keycloak/realms/rpsls-realm.json`. Wipe the Keycloak volume and restart:
```bash
docker compose down -v
docker compose up -d
```

**Fix — live (no wipe)**: Open `http://localhost:8080` → admin / admin → realm `rpsls` → **Clients** → `rpsls-api-admin` → **Service Account Roles** → Client roles dropdown → `realm-management` → add **`view-users`**.

---

### Keycloak returns `403 HTTPS required` on OIDC discovery

**What it means**: The running realm has `sslRequired != none` and the API is talking to Keycloak over plain HTTP.

**Fix**: The `keycloak-config` one-shot container patches this automatically on startup. If the container exited before completing, run it manually:
```bash
docker compose run --rm keycloak-config
```
Or patch directly:
```bash
docker exec rpsls-keycloak \
  /opt/keycloak/bin/kcadm.sh update realms/rpsls -s sslRequired=none \
  --server http://localhost:8080 --realm master --user admin --password admin
```

---

### Tests fail — Keycloak or PostgreSQL not available

Repository integration tests (`RPSSL.Application.Tests`) use **Testcontainers** — they spin up their own PostgreSQL instance per test run and do not require the Docker Compose stack to be running. If tests fail with a Docker connectivity error, ensure Docker Desktop is running. See [ADR-0009](adr/ADR-0009-testcontainers-for-repository-tests.md).

---

### SignalR negotiate blocked by CORS — `Access-Control-Allow-Origin` wildcard rejected

**Error**: `Access to fetch at 'http://localhost:5144/hubs/game/negotiate' has been blocked by CORS policy: The value of the 'Access-Control-Allow-Origin' header must not be the wildcard '*' when the request's credentials mode is 'include'`.

**Root cause**: `@microsoft/signalr` sends the negotiate `POST` with `credentials: 'include'` by default. Browser rules forbid `Access-Control-Allow-Origin: *` with credentialed requests. ASP.NET Core's `AllowAnyOrigin()` (triggered when `AllowedOrigins` is `["*"]`) always emits the wildcard header, making SignalR negotiation impossible.

**Fix**: `Cors:AllowedOrigins` must list specific origins (no wildcard), and the CORS policy must call `.AllowCredentials()`. Both are already applied — `appsettings.Development.json` lists `http://localhost:5173` and `http://localhost:3000`; `ConfigureCors` in `DependencyInjection.cs` calls `.AllowCredentials()`. For new environments, add the UI origin to `Cors:AllowedOrigins` and never use `"*"`.

---

### `NpgsqlOperationInProgressException` — `A command is already in progress`

**What it means**: Two callers tried to execute a command on the **same** physical `NpgsqlConnection` at the same time. The full exception path typically starts with `UserRepository.GetByExternalIdAsync` and the inner command belongs to the sweeper's `SELECT * FROM rounds WHERE state = @WaitingForMoves AND deadline_at <= @Now`.

**Root cause** (historical): The original DI registration used `AddSingleton<IDbConnection, NpgsqlConnection>`, giving every scoped repository and `PostgresAdvisoryLockService` the same physical connection. `GameTimerSweeperService` held it open running its tick query while a concurrent `UserSyncMiddleware` call tried to use the same connection.

**Current state — already fixed**: `IDbConnection` is now registered as **scoped** via a factory backed by a singleton `NpgsqlDataSource`. Each HTTP request scope and each sweeper tick scope receives its own pooled connection. `NpgsqlDataSource` manages the pool; connections are returned to the pool when the scope is disposed.

If you see this exception again, the likely cause is code that manually retains an `IDbConnection` across scopes (e.g., stashing it in a singleton service field). Trace the DI graph — any singleton that injects `IDbConnection` will capture the first scoped connection and hold it indefinitely.

**Verify the registration** in `RPSSL.Application/DependencyInjection.cs`:
```csharp
services.AddSingleton(NpgsqlDataSource.Create(dbConfig.ConnectionString));
services.AddScoped<IDbConnection>(_ => { var c = dataSource.CreateConnection(); c.Open(); return c; });
```
See [BACKEND_PLAN.md §14 B.2](BACKEND_PLAN.md) for the full rationale.

---

### `500` on first authenticated request — `23505: duplicate key value violates unique constraint "users_pkey"`

**What it means**: `UserSyncService.SyncCurrentUserAsync` → `UserRepository.UpsertAsync` — the INSERT received `id = 1` from the sequence and collided with the COMPUTER system user row that was seeded with `id = 1`.

**Root cause**: `GENERATED BY DEFAULT AS IDENTITY` does not advance the underlying sequence when a row is inserted with `OVERRIDING SYSTEM VALUE`. The COMPUTER user/player seed inserts (`id = 1`) leave the sequence pointing at 1. The first real user's INSERT then gets `id = 1` from the sequence and collides.

**Current state — already fixed in `DB_INIT_PG.sql`**: Two `setval` calls were added after the seed inserts to advance both sequences past the explicitly-used ids. This applies automatically on a fresh volume.

**Fix for a live database (no volume wipe)**:
```bash
docker exec rpsls-postgres psql -U rpsls -d rpsls -c \
  "SELECT setval(pg_get_serial_sequence('users',   'id'), (SELECT MAX(id) FROM users));
   SELECT setval(pg_get_serial_sequence('players', 'id'), (SELECT MAX(id) FROM players));"
```
The sequences advance to the current `MAX(id)` value (`is_called = true`), so the next INSERT gets `MAX(id) + 1`. Expected output: both `setval` calls return `1` (only COMPUTER rows exist), meaning the next id assigned will be `2`.

See [BACKEND_PLAN.md §14 B.3](BACKEND_PLAN.md) for the full rationale.
