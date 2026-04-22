# Deployment Guide — RPSSL

> **Navigation**: [Index](INDEX.md) · [Developer Guide](DEVELOPER_GUIDE.md) · [Architecture](ARCHITECTURE.md) · [Database](DATABASE.md)

---

## 1. Docker Compose (Local / CI)

All infrastructure dependencies are defined in `docker-compose.yml` at the repository root.

### Services

| Service | Container | Image | Port | Purpose |
|---------|-----------|-------|------|---------|
| `postgres` | `rpsls-postgres` | `postgres:16-alpine` | `5432` | PostgreSQL database |
| `keycloak` | `rpsls-keycloak` | `keycloak/keycloak:latest` | `8080` | Identity provider (dev mode) |
| `keycloak-config` | `rpsls-keycloak-config` | `keycloak/keycloak:latest` | — | One-shot init container; runs `kcadm.sh update realms/rpsls -s sslRequired=none` after Keycloak is healthy. `restart: "no"` — exits immediately after patching. |
| `api` | `rpsls-api` | Built from `rpssl-api/RPSSL/Dockerfile` | `5144` | .NET 10 backend API |
| `ui` | `rpsls-ui` | Built from `rpssl-ui/Dockerfile` | `3000` | React SPA served by nginx |

### Volumes

| Volume | Bind path | Contents |
|--------|----------|---------|
| `postgres-data` | `./Docker/postgres/data` | Persistent PostgreSQL data |
| `keycloak-data` | `./Docker/keycloak/data` | Keycloak H2 database + realm state |

The DB init script `rpssl-api/RPSSL/scripts/sql_scripts/DB_INIT_PG.sql` is mounted as `/docker-entrypoint-initdb.d/01-init.sql` and runs automatically on first container start when the data directory is empty.

The Keycloak realm JSON `Docker/keycloak/realms/rpsls-realm.json` is mounted as `/opt/keycloak/data/import` and imported on startup with `--import-realm`.

### Network

All services share the `rpsls-net` bridge network. The API connects to PostgreSQL at `postgres:5432` and Keycloak at `keycloak:8080` inside the compose stack. Host-machine clients reach the API at `http://localhost:5144`, Keycloak at `http://localhost:8080`, PostgreSQL at `localhost:5432`, and the containerized UI at `http://localhost:3000`.

### Commands

```bash
# Start all services (detached)
docker compose up -d

# Stop services, keep volumes
docker compose down

# Stop and wipe all data (full reset)
docker compose down -v

# Follow Keycloak logs
docker compose logs -f keycloak

# Follow API logs
docker compose logs -f api

# Follow PostgreSQL logs
docker compose logs -f postgres

# Check service health
docker compose ps
```

### Startup sequence

PostgreSQL is ready in ~5 seconds. Keycloak takes 30–90 seconds on first start (realm import), then `keycloak-config` runs automatically once Keycloak passes its healthcheck. The API service has `depends_on` health conditions for both.

```bash
# Wait for Keycloak healthcheck to go green (management port 9000)
until docker inspect rpsls-keycloak --format '{{.State.Health.Status}}' 2>/dev/null | grep -q healthy; do
  echo "Waiting for Keycloak..."; sleep 5
done

# Check that API is listening
curl -fsS http://localhost:5144/swagger/v2/swagger.json >/dev/null
```

### Healthchecks

Both long-running services have Docker healthchecks:

- **PostgreSQL**: `pg_isready -U rpsls` — interval 10s, retries 5.
- **Keycloak**: `timeout 3 bash -c '</dev/tcp/localhost/9000'` — probes the **management port 9000** (Keycloak 25+ serves `/health` on 9000, not 8080) using only bash builtins because the Keycloak UBI9-minimal image does not include `curl`. Interval 15s, start_period 60s, retries 10.

> **Note:** The Keycloak image does not ship `curl`. Any healthcheck that references `curl` will fail with `curl: command not found`. Use the bash TCP probe above or `wget`.

---

## 2. Keycloak Configuration

### Auto-import and SSL configuration

The `rpsls` realm is imported on container start from `Docker/keycloak/realms/rpsls-realm.json`. If the data directory already contains realm state (from a previous run), the import is skipped and the on-disk JSON is not re-applied.

> ⚠️ **Secret mismatch gotcha**: if you started Keycloak before the `rpsls-api-admin` client secret was set in the JSON, the live H2 database holds a different secret and the API's `UserSyncService` will receive 401 from the token endpoint. See [§6 — Keycloak admin client 401](#keycloak-admin-client-401--secret-mismatch) for diagnosis and fix commands.

The realm JSON sets `"sslRequired": "none"` for local dev. For any existing volume where a previous import persisted `sslRequired=external` or `sslRequired=all`, the `keycloak-config` one-shot service patches this automatically at startup via:

```bash
kcadm.sh update realms/rpsls -s sslRequired=none
```

This is required because the OIDC discovery endpoint (`/.well-known/openid-configuration`) returns `403 HTTPS required` when `sslRequired` is not `none` and the client connects over plain HTTP (which is the case in dev).

### Realm contents

| Item | Value | Notes |
|------|-------|-------|
| Realm name | `rpsls` | |
| Auth URL | `http://localhost:8080/realms/rpsls` | |
| Token endpoint | `http://localhost:8080/realms/rpsls/protocol/openid-connect/token` | |

**Clients:**

| Client ID | Type | Flow | Purpose |
|-----------|------|------|---------|
| `rpsls-ui` | Public | PKCE + Password (dev) | Frontend UI |
| `rpsls-api` | Confidential (bearer-only) | — | API token audience |
| `rpsls-api-admin` | Confidential | Client credentials | Keycloak Admin REST API calls from `UserSyncService` |

**Roles:**

| Role | Assigned to | Grants |
|------|------------|--------|
| `rpsls-user` | Registered users | All gameplay endpoints |
| `rpsls-admin` | Admin users | Ban, suspend, leaderboard reset |

### Admin console

URL: `http://localhost:8080`
Credentials: **admin / admin**

Use the console to create users, assign roles, inspect token contents, and manage clients.

### Exporting realm changes

After making changes via the admin console, export the updated realm JSON back to the repository:

```bash
docker exec rpsls-keycloak \
  /opt/keycloak/bin/kc.sh export \
  --file /opt/keycloak/data/import/rpsls-realm.json \
  --realm rpsls

# The file is already bind-mounted; verify the change
cat Docker/keycloak/realms/rpsls-realm.json | jq .realm
```

Commit the updated `rpsls-realm.json` so all developers get the change on next `docker compose down -v && docker compose up -d`.

---

## 3. API Configuration Reference

The API uses `appsettings.json` + `appsettings.{Environment}.json` with standard ASP.NET Core layering. Environment variable overrides use double-underscore notation: `Keycloak__Authority=http://...`.

### Required for a production-like environment

| Key | Example value | Purpose |
|-----|--------------|---------|
| `DbConfiguration:ConnectionString` | `Host=db;Port=5432;Database=rpsls;Username=rpsls;Password=secret` | PostgreSQL connection |
| `Keycloak:Authority` | `https://auth.example.com/realms/rpsls` | JWT issuer |
| `Keycloak:Audience` | `rpsls-api` | JWT audience claim |
| `Keycloak:AdminClientId` | `rpsls-api-admin` | Service account client ID |
| `Keycloak:AdminClientSecret` | *(secret)* | Service account client secret |
| `Keycloak:AdminBaseUrl` | `https://auth.example.com` | Keycloak Admin REST API base URL |
| `DistributedRandom:BaseUrl` | `https://codechallenge.boohma.com` | External random number service |
| `Cors:AllowedOrigins` | `["https://app.example.com"]` | Specific UI origin(s) — never `"*"` (incompatible with `AllowCredentials()` required by SignalR) |
| `Game:LobbyTimeoutSeconds` | `120` | Lobby expiry window |
| `Game:RoundTimeoutSeconds` | `10` | Per-round move deadline |
| `Game:DefaultTotalRounds` | `5` | Rounds per game |
| `Game:TimerSweeperIntervalMs` | `1000` | Hosted sweeper tick frequency |
| `Game:TimerSweeperParallelism` | `8` | Maximum concurrent expired-item handlers |

### Optional / tunable

| Key | Default | Purpose |
|-----|---------|---------|
| `Game:LobbyTimeoutSeconds` | `120` | How long lobbies stay open |
| `Game:RoundTimeoutSeconds` | `10` | How long each round timer runs |
| `Game:DefaultTotalRounds` | `5` | Rounds per game |
| `Game:TimerSweeperIntervalMs` | `1000` | Sweeper check frequency |
| `Game:TimerSweeperParallelism` | `8` | Max parallel sweeper tasks |
| `Keycloak:ClockSkewSeconds` | `30` | JWT clock skew tolerance |
| `Keycloak:RequireHttpsMetadata` | `false` | Set `true` in production |

---

## 4. Running the API in Docker

The API is built by `rpssl-api/RPSSL/Dockerfile` using the .NET 10 SDK image and published into the .NET 10 ASP.NET runtime image. The container exposes port `5144` and runs `RPSSL.Api.dll`.

The active compose service uses container-internal hostnames and environment-variable overrides:

```yaml
api:
  build:
    context: ./rpssl-api/RPSSL
    dockerfile: Dockerfile
  container_name: rpsls-api
  restart: unless-stopped
  environment:
    ASPNETCORE_ENVIRONMENT: Production
    ASPNETCORE_URLS: http://+:5144
    DbConfiguration__ConnectionString: "Host=postgres;Port=5432;Database=rpsls;Username=rpsls;Password=rpsls_password"
    Keycloak__Authority: "http://keycloak:8080/realms/rpsls"
    Keycloak__AdminBaseUrl: "http://keycloak:8080"
    Keycloak__AdminClientSecret: "rpsls-admin-secret-dev"
    DistributedRandom__BaseUrl: "https://codechallenge.boohma.com"
    Game__RoundTimeoutSeconds: "10"
  ports:
    - "5144:5144"
  networks:
    - rpsls-net
  depends_on:
    postgres:
      condition: service_healthy
    keycloak:
      condition: service_healthy
```

---

## 5. Health & Monitoring

### API health

ASP.NET Core health endpoints are not currently registered in `Program.cs`. Use Swagger JSON or container status for a basic readiness check:

```bash
curl -fsS http://localhost:5144/swagger/v2/swagger.json >/dev/null
docker compose ps api
```

### Keycloak health

The compose healthcheck probes Keycloak's management port `9000` from inside the container. Check the Docker health status:

```bash
docker inspect rpsls-keycloak --format '{{.State.Health.Status}}'
```

### PostgreSQL health

```bash
docker exec rpsls-postgres pg_isready -U rpsls
# Output: localhost:5432 - accepting connections
```

### Sweeper health

The `GameTimerSweeperService` logs each tick at `Debug` level. Set `Logging:LogLevel:Default` to `Debug` to observe. Watch for exceptions in the log — a crash stops the sweeper and rounds will not auto-resolve.

---

## 6. Data Reset

### Full reset (wipes all data)

```bash
docker compose down -v   # removes postgres-data and keycloak-data volumes
docker compose up -d     # re-creates containers, re-runs 01-init.sql, re-imports realm
```

**When to use**: After any Keycloak realm JSON change, when you hit the Keycloak admin client 401 (see below), or when you want a completely clean environment.

### Keycloak admin client 401 — secret mismatch

**Symptom**: Calling any authenticated v2 endpoint throws `500` with a log line like `"An error occurred executing /v2/Users/me: Response status code does not indicate success: 401"` during `KeycloakAdminClient.GetServiceAccountTokenAsync`.

**Cause**: The Keycloak realm JSON is only imported **once** — on first container start when `./Docker/keycloak/data/` is empty. If Keycloak was started before `"secret": "rpsls-admin-secret-dev"` was set in the realm JSON, the live H2 database holds a different (auto-generated) client secret. Every subsequent `docker compose up` reuses the volume and the import is skipped.

**Verify**:
```bash
curl -s -o /dev/null -w "%{http_code}" \
  -X POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token \
  -d "grant_type=client_credentials" \
  -d "client_id=rpsls-api-admin" \
  -d "client_secret=rpsls-admin-secret-dev"
# 401 → secret mismatch; 200 → secret is correct
```

**Fix — Option A (recommended, wipes data)**:
```bash
cd /path/to/repo   # root containing docker-compose.yml
docker compose down -v
docker compose up -d
```
Fresh import applies the realm JSON including `"secret": "rpsls-admin-secret-dev"`. Re-create any test users afterwards.

**Fix — Option B (keep data, inline secret update)**:
1. Open `http://localhost:8080` → admin / admin → realm `rpsls` → **Clients** → `rpsls-api-admin` → **Credentials** tab → **Regenerate**.
2. Copy the new secret.
3. Update `appsettings.Development.json`:
   ```json
   "AdminClientSecret": "<new-secret>"
   ```
4. Also export the realm JSON and commit the updated `secret` field so every developer gets it on their next volume wipe.

### Keycloak admin client 403 — missing `view-users` role

**Symptom**: User sync falls back to JWT claims (degraded) or — on older code — throws `500` with `"Response status code does not indicate success: 403"` during `KeycloakAdminClient.GetUserAsync`. The token request succeeds but the user-lookup call is rejected.

**Cause**: The `rpsls-api-admin` service account was not granted the `view-users` role from the `realm-management` client. This happens when Keycloak was first started before the `service-account-rpsls-api-admin` user entry (with `clientRoles`) was present in the realm JSON.

**Verify**:
```bash
# 1. Get a service-account token (should return 200 and an access_token)
curl -s -X POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token \
  -d "grant_type=client_credentials" \
  -d "client_id=rpsls-api-admin" \
  -d "client_secret=rpsls-admin-secret-dev" | python3 -m json.tool | grep access_token

# 2. Use the token to call the Admin REST API — 403 confirms the role is missing
curl -s -o /dev/null -w "%{http_code}" \
  -H "Authorization: Bearer <token>" \
  http://localhost:8080/admin/realms/rpsls/users
# 403 → add view-users role (see fix below); 200 → role is present
```

**Fix — persistent (recommended)**: The `service-account-rpsls-api-admin` entry with `view-users` is already in `Docker/keycloak/realms/rpsls-realm.json`. Wipe the volume and restart:
```bash
docker compose down -v
docker compose up -d
```

**Fix — live (no wipe)**: Open `http://localhost:8080` → admin / admin → realm `rpsls` → **Clients** → `rpsls-api-admin` → **Service Account Roles** → Client roles dropdown → `realm-management` → add **`view-users`**.

### Partial reset (DB only, keep Keycloak users)

```bash
docker exec -i rpsls-postgres psql -U rpsls -d rpsls -c "
  TRUNCATE round_moves, rounds, game_participants, games, leaderboard, leaderboard_resets, player_stats, players, users RESTART IDENTITY CASCADE;
"
# Re-seed COMPUTER
docker exec -i rpsls-postgres psql -U rpsls -d rpsls < rpssl-api/RPSSL/scripts/sql_scripts/DB_INIT_PG.sql
```

**Warning**: Truncating `users` without re-seeding will break all PVE functionality.
