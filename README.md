> **Navigation**: [Documentation Index](docs/INDEX.md) · [Developer Guide](docs/DEVELOPER_GUIDE.md) · [Architecture](docs/ARCHITECTURE.md) · [Gameplay Plan](docs/GAMEPLAY_PLAN.md) · [Game Rules](docs/GAME_RULES.md) · [API Reference](docs/api/API_REFERENCE.md)

# RPSSL — Rock Paper Scissors Spock Lizard

RPSSL is a full-stack game platform for Rock-Paper-Scissors-Spock-Lizard. It combines a .NET 10 backend, a React/TypeScript frontend, PostgreSQL persistence, Keycloak authentication, and SignalR realtime rooms into one developer-friendly interview project.

The product goal is simple: make the classic expanded RPSLS rules playable across solo, head-to-head, and multiplayer modes while keeping the codebase clean enough to demonstrate production engineering habits: explicit architecture boundaries, documented contracts, repeatable local setup, reliable game lifecycle behavior, and testable service seams.

---

## What This Project Does

| Capability | Current direction |
|------------|-------------------|
| PVE | Authenticated player vs COMPUTER, immediate room start, server-owned round resolution |
| PVP | Two-player lobby with frontend share links and realtime room transition |
| Multiplayer | 3-9 player lobby, `LobbyState` roster updates, pairwise scoring per round |
| Rejoin and resume | Refresh, reconnect, and copied room links preserve non-terminal games |
| Identity | Keycloak-backed users with `rpsls-user` and `rpsls-admin` roles |
| Administration | Minimal admin surface for ban, suspension, and leaderboard reset |
| Documentation | Markdown-first reference docs plus self-contained HTML diagrams |

The canonical lifecycle behavior lives in [docs/GAMEPLAY_PLAN.md](docs/GAMEPLAY_PLAN.md). The canonical move matrix and scoring rules live in [docs/GAME_RULES.md](docs/GAME_RULES.md).

---

## Quick Start for Developers

### Prerequisites:
- Docker Desktop
- .NET 10 SDK
- Node.js 18+

Development was done primarily on macOS. The same Docker Compose and local development commands work on Linux-based systems with the prerequisites above installed.

### Local setup and configuration instructions are in the [Developer Guide](docs/DEVELOPER_GUIDE.md), but the absolute minimum to get both API and UI running locally is:
- Docker Compose for PostgreSQL and Keycloak
- `dotnet run` for the API
- `npm run dev` for the UI

### Ideal quick start to run the complete product with local infrastructure, API, and UI:
```bash
docker compose up -d
```

### 1. Start local infrastructure (for development purposes)

```bash
docker compose up keycloak postgres -d
```

This starts PostgreSQL and Keycloak. The full compose stack can also build and run the API and UI; see [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) for service details, health checks, and reset commands.

### 2. Run the API

```bash
cd rpssl-api/RPSSL
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj
```

Swagger runs at `http://localhost:5144/swagger`.

### 3. Run the UI

```bash
cd rpssl-ui
cp .env.local.example .env.local
npm install
npm run dev
```

The UI runs at `http://localhost:5173`.

### Default demo accounts and login flow

Keycloak imports the local realm, roles, clients, and demo users from [Docker/keycloak/realms/rpsls-realm.json](Docker/keycloak/realms/rpsls-realm.json).

| Account type | Username | Password | Roles |
|--------------|----------|----------|-------|
| Standard user | `player` | `player` | `rpsls-user` |
| Admin user | `admin` | `admin` | `rpsls-user`, `rpsls-admin` |

To sign in, open the running web app and start the login flow from the UI. Use `http://localhost:3000` when running the full Docker Compose stack, or `http://localhost:5173` when running the UI locally with Vite. The app redirects to Keycloak at `http://localhost:8080/realms/rpsls`; enter one of the demo account credentials above, then Keycloak redirects back to the web app.

Change demo usernames, passwords, emails, and realm roles in [Docker/keycloak/realms/rpsls-realm.json](Docker/keycloak/realms/rpsls-realm.json) before the first Keycloak startup. Keycloak imports the realm on startup when its local data store is empty, so changes made after startup require resetting the Keycloak data volume or replacing the realm in Keycloak manually.

### Windows PowerShell equivalent

On Windows, use Docker Desktop with the WSL 2 backend, .NET 10 SDK, and Node.js 18+. The same URLs apply: Docker Compose serves the UI at `http://localhost:3000`, and local Vite development serves it at `http://localhost:5173`.

To run the complete Docker Compose stack from the repository root:

```powershell
docker compose up -d
```

To run infrastructure in Docker and the API/UI locally, use separate PowerShell terminals.

Terminal 1:

```powershell
docker compose up keycloak postgres -d
```

Terminal 2:

```powershell
Set-Location rpssl-api/RPSSL
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj
```

Terminal 3:

```powershell
Set-Location rpssl-ui
Copy-Item .env.local.example .env.local -Force
npm install
npm run dev
```

For complete setup, token, Keycloak, build, test, and troubleshooting instructions, use the [Developer Guide](docs/DEVELOPER_GUIDE.md).

---

## Architecture Briefing

The backend uses a strict five-project .NET 10 structure:

```text
RPSSL.Api -> RPSSL.Application -> RPSSL.Infrastructure -> RPSSL.Core
```

`RPSSL.Api` hosts controllers, middleware, SignalR, Swagger, and hosted services. `RPSSL.Application` owns implementations and Dapper repositories. `RPSSL.Infrastructure` owns interfaces, request models, validators, options, and hub payload models. `RPSSL.Core` owns pure entities, enums, DTOs, rules, and the `Result<T>` pattern.

The frontend is a React 19 + TypeScript + Vite SPA using React Router, `react-oidc-context`, `@microsoft/signalr`, Tailwind CSS v4, React Context, and hooks. It targets the v2 API surface for all new gameplay and treats v1 as frozen legacy quickplay.

Start with:

| Area | Read first |
|------|------------|
| Architecture | [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) |
| Backend implementation plan | [docs/BACKEND_PLAN.md](docs/BACKEND_PLAN.md) |
| Frontend implementation plan | [docs/UI_PLAN.md](docs/UI_PLAN.md) |
| API contracts | [docs/api/API_REFERENCE.md](docs/api/API_REFERENCE.md) |
| SignalR contracts | [docs/api/SIGNALR_GUIDE.md](docs/api/SIGNALR_GUIDE.md) |
| Database schema | [docs/DATABASE.md](docs/DATABASE.md) |
| Architecture decisions | [docs/adr/README.md](docs/adr/README.md) |

---

## Product Direction

RPSSL is heading toward a complete authenticated v2 gameplay experience:

1. Stable game creation across PVE, PVP, and multiplayer.
2. Reliable lobby sharing through frontend `/play/join/{joinToken}` links.
3. Refresh-safe and reconnect-safe rooms using `JoinGameGroup(gameGuid)`.
4. Clear user-facing error states instead of generic failure banners.
5. Complete realtime lifecycle events for lobby, round, completion, and abort flows.
6. Admin and leaderboard features that reflect completed games without leaking internal database IDs.

The current product contract is documented in [docs/GAMEPLAY_PLAN.md](docs/GAMEPLAY_PLAN.md), and near-term implementation tasks are tracked in the plan/task documents listed below.

---

## Repository Layout

| Path | Purpose |
|------|---------|
| `rpssl-api/RPSSL/` | .NET 10 backend solution |
| `rpssl-ui/` | React/TypeScript SPA |
| `docs/` | Canonical documentation suite |
| `docs/diagrams/` | Self-contained interactive HTML diagrams |
| `Docker/` | Keycloak realm config and local data volumes |
| `docker-compose.yml` | Local PostgreSQL, Keycloak, API, and UI orchestration |

Before contributing inside a subproject, read the nearest `AGENTS.md`: [root](AGENTS.md), [API](rpssl-api/RPSSL/AGENTS.md), or [UI](rpssl-ui/AGENTS.md).

---

## Documentation You Should Always Link

The full canonical map is [docs/INDEX.md](docs/INDEX.md). This README intentionally links the main docs directly so a new contributor can land anywhere and still find the source of truth.

### Start Here

| Document | Purpose |
|----------|---------|
| [docs/INDEX.md](docs/INDEX.md) | Canonical map of every documentation file |
| [docs/index.html](docs/index.html) | Browser-friendly card index |
| [docs/DEVELOPER_GUIDE.md](docs/DEVELOPER_GUIDE.md) | Local setup, configuration, build, test, and workflow |

### Product and Gameplay

| Document | Purpose |
|----------|---------|
| [docs/GAMEPLAY_PLAN.md](docs/GAMEPLAY_PLAN.md) | Lifecycle contract for create, join, room, leave, refresh, reconnect, and abort flows |
| [docs/GAME_RULES.md](docs/GAME_RULES.md) | Move matrix, scoring, modes, timers, and one-active-game rule |

### Engineering References

| Document | Purpose |
|----------|---------|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Backend layers, dependency rules, component registry, request traces |
| [docs/DATABASE.md](docs/DATABASE.md) | Tables, columns, indexes, views, enums, and seed data |
| [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) | Docker Compose, Keycloak, health checks, deployment settings |
| [docs/api/API_REFERENCE.md](docs/api/API_REFERENCE.md) | HTTP endpoints, auth, request/response schemas, errors |
| [docs/api/SIGNALR_GUIDE.md](docs/api/SIGNALR_GUIDE.md) | Hub methods, events, payloads, reconnect sequence |
| [docs/adr/README.md](docs/adr/README.md) | Architecture Decision Records |

### Plans and Task Checklists

| Document | Purpose |
|----------|---------|
| [docs/BACKEND_PLAN.md](docs/BACKEND_PLAN.md) | Backend implementation plan |
| [docs/BACKEND_PLAN_TASKS.md](docs/BACKEND_PLAN_TASKS.md) | Backend execution checklist |
| [docs/UI_PLAN.md](docs/UI_PLAN.md) | Frontend implementation plan |
| [docs/UI_PLAN_TASKS.md](docs/UI_PLAN_TASKS.md) | Frontend execution checklist |
| [docs/DB_SCHEMA_PLAN.md](docs/DB_SCHEMA_PLAN.md) | Database design plan |
| [docs/DB_SCHEMA_TASKS.md](docs/DB_SCHEMA_TASKS.md) | Database execution checklist |
| [docs/DOCUMENTATION_PLAN.md](docs/DOCUMENTATION_PLAN.md) | Documentation suite plan |
| [docs/DOCUMENTATION_PLAN_TASKS.md](docs/DOCUMENTATION_PLAN_TASKS.md) | Documentation execution checklist |

### Interactive Diagrams

| Diagram | Purpose |
|---------|---------|
| [docs/diagrams/architecture-layers.html](docs/diagrams/architecture-layers.html) | Backend layer relationships |
| [docs/diagrams/er-diagram.html](docs/diagrams/er-diagram.html) | Database entity relationships |
| [docs/diagrams/api-overview.html](docs/diagrams/api-overview.html) | API surface overview |
| [docs/diagrams/signalr-flow.html](docs/diagrams/signalr-flow.html) | Realtime gameplay and reconnect flows |
| [docs/diagrams/move-matrix.html](docs/diagrams/move-matrix.html) | Interactive RPSLS outcome matrix |

---

## Build and Test Shortcuts

```bash
# Backend
cd rpssl-api/RPSSL
dotnet build RPSSL.slnx
dotnet test RPSSL.slnx

# Frontend
cd rpssl-ui
npm run build
npm run lint
```

See [docs/DEVELOPER_GUIDE.md](docs/DEVELOPER_GUIDE.md) for expected results and coverage guidance.

---

## Contribution Rules of Thumb

| Rule | Why it matters |
|------|----------------|
| Update docs with contract changes | The docs are the source of truth for frontend/backend coordination |
| Keep v1 frozen | New gameplay belongs in authenticated v2 endpoints |
| Expose GUIDs, never internal integer IDs | Database IDs are internal implementation details |
| Use facade interfaces at controller boundaries | Keeps API controllers thin and architecture-compliant |
| Use `useApi()` and `useCurrentUser()` in UI components | Keeps auth, token expiry, and profile state centralized |
| Treat refresh/reconnect as preservation paths | Users should not accidentally leave a game by reloading |

For deeper rules, read [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/UI_PLAN.md](docs/UI_PLAN.md), and the relevant `AGENTS.md`.

### Documentation suite disclaimer:
> ** Docs & Diagrams were generated by AI following the plans and contracts in the documentation suite. IT was generated using the Spec/Plan-driven approach (see *_PLAN.md_ and *_PLAN_TASKS.md_ files for reference).