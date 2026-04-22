# Documentation Plan: RPSSL

> **Navigation**: [Index](INDEX.md) · [Documentation Tasks](DOCUMENTATION_PLAN_TASKS.md) · [Architecture](ARCHITECTURE.md) · [Developer Guide](DEVELOPER_GUIDE.md)

This document defines the full documentation suite for the RPSSL (Rock-Paper-Scissors-Spock-Lizard) system. It targets two audiences: **backend developers** onboarding to the codebase, and **frontend/client developers** consuming the API. Every section specifies the output artifact, its audience, and the diagrams or content it must contain.

---

## 0. Guiding Principles

- **Single source of truth**: Every diagram, table, and decision rationale lives in exactly one canonical file; other files link to it.
- **Linked Markdown**: All `.md` files cross-reference each other via relative links. A reader should never dead-end.
- **Self-contained HTML**: Every `.html` diagram file embeds its own CSS, JavaScript (e.g. Mermaid.js via CDN with an integrity hash), and data. It must render correctly when opened directly from the filesystem (`file://` protocol) with no build step.
- **Markdown-first, HTML-enhanced**: Markdown holds the narrative; `.html` files hold only the interactive/visual renderings of the same diagrams, linked from the Markdown. No documentation duplicated — HTML supplements, never replaces.
- **Docs folder layout**: All documentation files live in `/docs/`. Subdirectory `docs/diagrams/` holds all `.html` diagram files. Sub-folder `docs/api/` holds hand-written API contract files.
- **No code in docs**: Docs never import from `src/`. Diagrams are drawn from reading the code, not auto-generated at build time (except the Swagger JSON which is snapshotted).

---

## 1. Architecture Overview

**Output**: `docs/ARCHITECTURE.md` + `docs/diagrams/architecture-layers.html`

**Audience**: Developer onboarding.

### 1.1 Solution Layer Diagram

A top-down box diagram showing the five projects and the allowed dependency edges:

```text
RPSSL.Api  ──►  RPSSL.Api.AppConfiguration
    │
    ▼
RPSSL.Application  ──►  RPSSL.Core
    │                        ▲
    ▼                        │
RPSSL.Infrastructure  ───────┘
```

Rules annotated on each arrow:
- `Api` → `Application`: controller resolves facades via DI only; no `new`.
- `Api` → `Infrastructure`: controller receives DTOs/request models from the shared contract layer.
- `Application` → `Infrastructure`: implements interfaces defined there.
- `Application` → `Core`: reads entities, enums, domain rules.
- `Infrastructure` → `Core`: interfaces reference `Core` enums and DTOs.

**HTML diagram**: Interactive layered SVG with hover tooltips showing which namespaces live in each project.

### 1.2 Request Lifecycle Narrative

Step-by-step description of a `POST /v2/games/pve` call from wire to DB and back:

1. JWT validated by Keycloak middleware.
2. `UserSyncMiddleware` runs once — populates `ICurrentUserContext` from `IUserSyncService` if not already set.
3. Controller calls `IGameFacadeService.StartPveAsync`.
4. Facade resolves/guards the current player, including active suspensions.
5. Facade calls `IGameOrchestrator.StartGameAsync`.
6. Orchestrator acquires a per-player advisory lock, enforces the one-active-game rule via `IGameParticipantRepository`, creates a `GameEntity`, inserts participants, and creates round 1.
7. Facade maps `GameEntity` → `GameDto`.
8. Controller returns `200 OK`; typed domain exceptions are mapped centrally by `GlobalErrorHandler`.

### 1.3 Component Registry

A table listing every interface in `RPSSL.Infrastructure/Abstractions/`, its implementing class in `RPSSL.Application/`, its DI lifetime, and its purpose in one sentence.

---

## 2. Developer Onboarding Guide

**Output**: `docs/DEVELOPER_GUIDE.md`

**Audience**: New backend developers.

Sections:

### 2.1 Prerequisites

- .NET 10 SDK, Docker Desktop, a Keycloak-aware REST client (Bruno or Postman collection link).
- OS-specific notes (macOS tested; Linux expected to work; Windows WSL2 recommended).

### 2.2 Local Environment Setup

Step-by-step:

1. Clone the repo.
2. `docker compose up -d` from the repo root (starts `rpsls-postgres` on 5432, `rpsls-keycloak` on 8080).
3. Wait for Keycloak's Docker healthcheck on management port 9000.
4. Run DB init: the `01-init.sql` script is auto-mounted; first `postgres` container start applies it.
5. `dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj` — API starts on `http://localhost:5144` by default.
6. Open `http://localhost:5144/swagger` — Swagger UI listing both v1 and v2 groups.

### 2.3 Keycloak Configuration

- Realm: `rpsls`, auto-imported from `Docker/keycloak/realms/rpsls-realm.json`.
- Clients: `rpsls-api` (bearer-only, service account enabled), `rpsls-ui` (public, PKCE).
- Roles: `rpsls-user` (gameplay access), `rpsls-admin` (ban/suspend/leaderboard-reset).
- Getting a dev token: `POST http://localhost:8080/realms/rpsls/protocol/openid-connect/token` with client `rpsls-ui`, grant `password` (dev realm has password grant enabled).

### 2.4 Configuration Reference

Annotated `appsettings.json` schema table: every key, its type, its default, and what breaks if missing.

### 2.5 Build, Test, and Coverage

```bash
dotnet build RPSSL.slnx
dotnet test RPSSL.slnx
./scripts/run_coverage.sh   # generates coverage-report/index.html
```

Explanation of the four test assemblies and what each covers.

### 2.6 Code Conventions

Summary of the rules from `AGENTS.md`: facade pattern, DI extension blocks, typed error boundaries for v2, legacy `Result<T>` quickplay path, no entity references in controllers, no `*V2` naming.

### 2.7 Adding a New Feature — Checklist

Step-by-step walkthrough with a concrete example (`POST /v2/players/me/profile`):
1. Define DTO in `RPSSL.Core/DTOs/`.
2. Define request model + validator in `RPSSL.Infrastructure/Models/`.
3. Define interface in `RPSSL.Infrastructure/Abstractions/`.
4. Implement service in `RPSSL.Application/Services/`.
5. Register in `RPSSL.Application/DependencyInjection.cs`.
6. Add controller action in the correct versioned folder.
7. Write unit tests (MockSetup pattern) and repository integration tests (Testcontainers).

### 2.8 Database Migrations

No EF Core — raw SQL only. Migration workflow: add a new numbered script to `scripts/sql_scripts/`, document in `DB_SCHEMA_PLAN.md`. For local re-init: `docker compose down -v && docker compose up -d`.

---

## 3. Database Documentation

**Output**: `docs/DATABASE.md` + `docs/diagrams/er-diagram.html`

**Audience**: Developers and DBAs.

### 3.1 ER Diagram

Interactive HTML ER diagram showing all tables (`users`, `players`, `player_stats`, `games`, `game_participants`, `rounds`, `round_moves`, `leaderboard`, `leaderboard_resets`), all FK relationships, and column types. Uses an HTML+JS renderer (e.g. Mermaid `erDiagram`).

Companion Markdown section embeds a Mermaid code block for GitHub rendering.

### 3.2 Table Reference

For each table: column list, types, nullability, FK targets, indexes, and business meaning in plain English. Sourced from `DB_SCHEMA_PLAN.md`.

### 3.3 Views

`vw_leaderboard`: definition, purpose, columns returned, filter criteria (`is_active = true`, `p.is_inactive = false`).

### 3.4 Seed Data

The seeded COMPUTER user/player (`id=1`), why it exists, and what breaks if it is removed.

### 3.5 Enum Mapping

Table mapping every C# enum value to its `smallint` DB value: `GameMode`, `GameStatus`, `RoundState`, `Move`, `RoundResults`, `MatchResults`, `AbortReason`.

---

## 4. API Reference

**Output**: `docs/api/API_REFERENCE.md` + `docs/api/swagger-snapshot.json` + `docs/diagrams/api-overview.html`

**Audience**: Frontend developers and integration partners.

### 4.1 Authentication

How to obtain a token (Keycloak PKCE flow for the UI, password grant for local dev). Token structure: claims used by the API (`sub`, `preferred_username`, `email`, `realm_access.roles`). How to pass the token: `Authorization: Bearer <token>`.

### 4.2 Versioning

`/v1/` — anonymous quickplay (legacy, frozen). `/v2/` — full authenticated surface (default). URL-segment versioning. Sunset policy for v1.

### 4.3 v1 Endpoints

| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| GET | `/v1/game/choices` | None | List all valid moves |
| GET | `/v1/game/choice` | None | Random move selection |
| POST | `/v1/game/play` | None | Play a single anonymous round |

### 4.4 v2 Endpoint Groups

#### Users
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| GET | `/v2/Users/me` | User | Current user profile + active game |
| POST | `/v2/Users/me/deactivate` | User | Self-deactivate user account |
| POST | `/v2/Users/me/reactivate` | User | Reactivate user account |

#### Players
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| POST | `/v2/Players/me/profile` | User | Create or update player display name |
| POST | `/v2/Players/me/deactivate` | User | Self-deactivate player profile (hides from leaderboard) |
| POST | `/v2/Players/me/reactivate` | User | Reactivate player profile |

#### Games
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| POST | `/v2/Games/pve` | User | Start a PVE game immediately |
| POST | `/v2/Games/pvp` | User | Create a PVP lobby |
| POST | `/v2/Games/multiplayer` | User | Create a multiplayer lobby (`expectedPlayers` in body) |
| POST | `/v2/Games/join/{joinToken}` | User | Join a lobby by its join token |
| POST | `/v2/Games/{gameGuid}/leave` | User | Leave an active game |
| POST | `/v2/Games/{gameGuid}/rounds/{roundNumber}/move` | User | Submit a move for a specific round |
| GET | `/v2/Games/{gameGuid}/state` | User | Full game state snapshot (reconnect support) |

#### Leaderboard
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| GET | `/v2/Leaderboard/{mode}/{top?}` | None | Top-N leaderboard for a game mode (default top=10) |
| POST | `/v2/Leaderboard/reset` | Admin | Reset leaderboard for a mode (`gameMode`, `reason` in body) |

#### Admin
| Method | Route | Auth | Description |
|--------|-------|------|-------------|
| POST | `/v2/admin/users/{userGuid}/ban` | Admin | Permanently ban a user (`reason` in body) |
| POST | `/v2/admin/users/{userGuid}/unban` | Admin | Revoke a user ban |
| POST | `/v2/admin/players/{playerGuid}/suspend` | Admin | Temporarily suspend a player (`suspendedUntil`, `reason` in body) |
| POST | `/v2/admin/players/{playerGuid}/unsuspend` | Admin | Lift a player suspension |

### 4.5 Request / Response Schemas

For each endpoint: full JSON request body schema (if applicable), all response DTO fields with types, validation rules, and example payloads. Sourced from FluentValidation validators and `RPSSL.Core/DTOs/`.

### 4.6 Error Format

Standard error envelope (`{ "error": "snake_case_code", "message": "..." }`). Full table of all error codes, associated HTTP status, and the condition that produces them.

### 4.7 Swagger Snapshot

`docs/api/swagger-snapshot.json` — an OpenAPI 3.0 JSON snapshot captured from the running API. Kept in source control so frontend devs can use it without running the API.

A helper script `scripts/capture-swagger.sh` automates the capture:

```bash
# Requires: API running on the checked-in HTTP launch profile
RPSSL_API_URL=http://localhost:5144 ./scripts/capture-swagger.sh
# Writes docs/api/swagger-snapshot.json
```

The script calls `GET {RPSSL_API_URL}/swagger/v2/swagger.json`, pretty-prints the JSON, and writes it to `docs/api/swagger-snapshot.json`. This is a **manual step** run by a developer after any API surface change. Updated procedure documented in `DEVELOPER_GUIDE.md §5`.

### 4.8 API Overview Diagram (HTML)

An interactive HTML page rendering the endpoint tree grouped by resource with color-coded auth requirements. No framework — plain HTML+CSS+JS table with filters by version, method, and auth level.

---

## 5. SignalR / Real-Time Integration Guide

**Output**: `docs/api/SIGNALR_GUIDE.md` + `docs/diagrams/signalr-flow.html`

**Audience**: Frontend developers.

### 5.1 Connection

Hub URL: `/hubs/game`. Auth: pass JWT as query param `access_token` (SignalR JS client convention) or in `Authorization` header. Requires `rpsls-user` role.

Connection lifecycle: `OnConnectedAsync` syncs the user once and stores `UserId`/`PlayerId` in the connection context. No re-sync on subsequent hub calls.

### 5.2 Client → Server Methods

| Method | Parameters | Description |
|--------|-----------|-------------|
| `JoinGameGroup` | `gameGuid: string` | Subscribe to all game events for this game. Returns `GameStateDto`. |
| `LeaveGameGroup` | `gameGuid: string` | Unsubscribe from game events. |

### 5.3 Server → Client Events

| Event | Payload | Trigger |
|-------|---------|---------|
| `LobbyState` | `LobbyStateDto` | Pending lobby participant list changes. |
| `GameStarted` | `GameStartedDto` | Lobby fills to expected capacity. |
| `RoundStarted` | `{ roundNumber, deadlineAt, connectedPlayerGuids }` | New round created; timer starts. |
| `RoundResolved` | `RoundResultDto` | All moves in or timer expired. |
| `GameCompleted` | `GameCompletedDto` | Final round resolved. |
| `GameAborted` | `{ reason }` | Lobby timeout, mass disconnect, admin abort. |
| `ParticipantConnectionChanged` | `{ playerGuid, connected }` | Player connects or disconnects. |
| `MoveAcknowledged` | `{ roundNumber }` | Server received this player's move (private, only to sender). |

### 5.4 Sequence Diagrams

#### PVE Game Flow (Markdown Mermaid + HTML interactive)

```text
Client              API (HTTP)          GameHub (WS)        DB
  |── POST /v2/games/pve ──────────────►|                   |
  |◄── 200 { gameGuid } ────────────────|                   |
  |── Connect /hubs/game ───────────────────────────────────►|
  |── JoinGameGroup(gameGuid) ──────────────────────────────►|
  |◄── GameStateDto ────────────────────────────────────────|
  |◄── RoundStarted(1) ─────────────────────────────────────|
  |── SubmitMove(gameGuid, move) ───────────────────────────►|
  |◄── MoveAcknowledged(1) ─────────────────────────────────|
  |◄── RoundResolved(result) ───────────────────────────────|
  ... (rounds 2-5)
  |◄── GameCompleted(finalState) ───────────────────────────|
```

#### PVP Lobby Flow

Two-client sequence showing both players connecting, lobby fill triggering `GameStarted`, simultaneous round submission, and `RoundResolved` broadcast to both.

### 5.5 Reconnect Flow

How to restore state after a dropped connection:
1. Reconnect the WebSocket.
2. Call `JoinGameGroup(gameGuid)` — returns full `GameStateDto` and resubscribes to group events.
3. Alternatively, HTTP `GET /v2/games/{guid}/state` for non-WebSocket clients; this does not subscribe to group events.

### 5.6 Move Secrecy

During an active round, the server never broadcasts an opponent's move. Only `RoundResolved` reveals all moves simultaneously. `MoveAcknowledged` is sent only to the submitting client.

---

## 6. Game Rules Reference

**Output**: `docs/GAME_RULES.md` + `docs/diagrams/move-matrix.html`

**Audience**: Frontend developers, QA.

### 6.1 Moves

Five moves: `Rock(1)`, `Paper(2)`, `Scissors(3)`, `Spock(4)`, `Lizard(5)`.

### 6.2 Win Matrix

Full 5×5 table. Every cell states which move wins and the flavor text reason (e.g. "Spock vaporizes Rock").

**HTML diagram**: Interactive 5×5 colored grid. Hovering a cell highlights the winning move and shows the reason string.

### 6.3 Scoring

- Win a round: `+2` points.
- Draw a round: `+1` point.
- Lose a round or forfeit (timer expired, no move submitted): `+0` points.
- Game match result: determined by total round points. Ties in points = game draw.

### 6.4 Game Modes

| Mode | Participants | Lobby | Rounds | COMPUTER plays? |
|------|-------------|-------|--------|-----------------|
| PVE | 2 (human + COMPUTER) | None | Configurable | Yes (random move) |
| PVP | 2 humans | Yes (2-min default) | Configurable | No |
| PvpMultiplayer | 3–9 humans | Yes | Configurable | No |

---

## 7. Deployment & Operations Guide

**Output**: `docs/DEPLOYMENT.md`

**Audience**: Developers, DevOps.

### 7.1 Docker Compose (Local / CI)

Service map: `rpsls-postgres` (PostgreSQL 16), `rpsls-keycloak` (Keycloak latest, dev mode). Network: `rpsls-net` bridge. Healthchecks and startup ordering. Mount paths for persistent data and DB init script.

Commands:
```bash
docker compose up -d                    # start all services
docker compose down                     # stop (keep volumes)
docker compose down -v                  # stop and wipe data
docker compose logs -f keycloak         # follow Keycloak logs
```

### 7.2 Keycloak Setup

Auto-imported realm `rpsls` from `Docker/keycloak/realms/rpsls-realm.json`. Clients, roles, and service account described. Admin console: `http://localhost:8080` (admin/admin). How to export realm changes back to JSON.

### 7.3 API Configuration

All `appsettings.json` keys required in production: `DbConfiguration:ConnectionString`, `Keycloak:*`, `DistributedRandom:BaseUrl`, `Cors:AllowedOrigins`, and `Game:*`. Environment variable override convention.

### 7.4 Running the API in Docker

The `api` service in `docker-compose.yml` is active and built from `rpssl-api/RPSSL/Dockerfile`. This section documents its container port (`5144`) and required env vars.

### 7.5 Health & Monitoring

API readiness via Swagger JSON/container status; health endpoints are not registered. Keycloak readiness via Docker health status on management port 9000. PostgreSQL readiness via `pg_isready`.

---

## 8. Architecture Decision Records (ADR)

**Output**: `docs/adr/` directory, one `.md` file per decision.

**Audience**: All developers (current and future).

ADRs record *why* a significant technical decision was made, what alternatives were rejected, and what the consequences are. They are immutable once accepted — superseded decisions get a new ADR that references the old one.

### 8.1 ADR Format

Each file is named `ADR-NNNN-short-title.md` and follows this template:

```markdown
# ADR-NNNN: Title

**Status**: Accepted | Superseded by ADR-XXXX | Proposed
**Date**: YYYY-MM-DD
**Deciders**: (names or roles)

## Context
What situation or problem forced a decision?

## Decision
What was decided?

## Alternatives Considered
What else was evaluated and why was it rejected?

## Consequences
Positive and negative consequences of this decision.
```

### 8.2 Initial ADR Set

The following decisions warrant capture as the founding ADRs:

| # | Title | Key choice |
|---|-------|-----------|
| 0001 | Five-layer solution structure | `Core / Infrastructure / Application / Api / Api.AppConfiguration` split |
| 0002 | Result pattern over exceptions | `Result<T>` for business errors; exceptions only for infrastructure faults |
| 0003 | Dapper over EF Core | Raw SQL + Dapper; no ORM migrations |
| 0004 | Keycloak for authentication | External OIDC provider; JWT bearer; realm `rpsls` |
| 0005 | Int PK + UUID external ID on every table | Surrogate int FK for joins; UUID for external API exposure |
| 0006 | Once-per-request user sync via middleware | `UserSyncMiddleware` + `ICurrentUserContext`; no per-service sync |
| 0007 | SignalR hub with `Context.Items` for player identity | Single sync in `OnConnectedAsync`; hub methods read from `Context.Items` |
| 0008 | Facade pattern at controller boundary | Controllers touch only facade interfaces; entities never cross the boundary |
| 0009 | Testcontainers for repository integration tests | Real PostgreSQL in CI; no mocking of DB layer |
| 0010 | No V2 suffix in any code artifact | Versioning via URL segment only; class/file names are version-neutral |
| 0011 | Build-time environment config | UI receives Vite env values at build/container start |
| 0012 | MapInboundClaims false | Preserve raw JWT claim names (`sub`, `email`, `preferred_username`) |
| 0013 | Keycloak 26 logout without id token hint | Logout compatibility with current Keycloak behavior |

---

## 9. HTML Diagram Inventory

All HTML files live in `docs/diagrams/`. Each must be self-contained (Mermaid.js from CDN, integrity hash, fallback message if offline).

| File | Content | Source section |
|------|---------|----------------|
| `architecture-layers.html` | Solution layer diagram | §1.1 |
| `er-diagram.html` | Database ER diagram | §3.1 |
| `api-overview.html` | Endpoint tree with filters | §4.8 |
| `signalr-flow.html` | PVE + PVP sequence diagrams | §5.4 |
| `move-matrix.html` | 5×5 move win matrix | §6.2 |

---

## 10. Index / Navigation Page

**Output**: `docs/INDEX.md`

A single entry-point markdown file listing every doc with a one-sentence summary and a link. Also a `docs/index.html` mirror of the same content with card-style layout for repo hosting.

---

## Appendix A — Diagram Tooling Decisions

- **Markdown diagrams**: Mermaid code blocks (rendered by GitHub, JetBrains IDEs, and most Markdown viewers).
- **HTML diagrams**: Mermaid.js loaded from CDN (`https://cdn.jsdelivr.net/npm/mermaid/dist/mermaid.min.js`). For the move matrix and API overview, plain HTML+CSS tables (no JS library needed — they are static).
- **No build step**: All HTML files work when opened directly. CDN resources are fetched at open time; an offline note is shown if the CDN is unreachable.
- **Integrity**: CDN `<script>` tags include `integrity` and `crossorigin` attributes.

---

## Appendix B — Living Document Policy

| Document | Update trigger |
|----------|---------------|
| `ARCHITECTURE.md` | New project added, DI pattern changed |
| `DATABASE.md` | New table, column, view, or enum value |
| `API_REFERENCE.md` | Any endpoint added, removed, or schema-changed |
| `SIGNALR_GUIDE.md` | New hub method or server event |
| `GAME_RULES.md` | Rule change in `MoveProcessingEngine` |
| `DEPLOYMENT.md` | New service added to docker-compose, config key added |
| `docs/adr/ADR-NNNN-*.md` | Any significant architectural decision made or reversed |
| `swagger-snapshot.json` | After any API surface change (run `scripts/capture-swagger.sh`) |
| HTML diagrams | When the corresponding Markdown section changes |
