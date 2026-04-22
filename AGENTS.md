# AGENTS.md — RPSSL Monorepo Root

Rock-Paper-Scissors-Spock-Lizard — full-stack application with a .NET 10 backend API and a React/TypeScript frontend.

## Repository Layout

| Folder | Description |
|---|---|
| `rpssl-api/RPSSL/` | .NET 10 backend API — see its own [`AGENTS.md`](rpssl-api/RPSSL/AGENTS.md) |
| `rpssl-ui/` | React/TypeScript SPA — see its own [`AGENTS.md`](rpssl-ui/AGENTS.md) |
| `docs/` | Shared documentation (API reference, game rules, architecture, ADRs) |
| `Docker/` | Keycloak realm config + PostgreSQL data volumes |
| `docker-compose.yml` | Starts PostgreSQL + Keycloak for local dev |

## Starting the Full Stack Locally

```bash
# 1. Start infrastructure (PostgreSQL + Keycloak)
docker compose up -d

# 2. Start the API (from rpssl-api/RPSSL/)
dotnet run --project src/RPSSL.Api/RPSSL.Api.csproj

# 3. Start the UI (from rpssl-ui/)
npm run dev
```

Keycloak admin console: `http://localhost:8080` (realm `rpsls`). API Swagger: `http://localhost:5144/swagger`.

## Key Shared Documentation

| Doc | What it covers |
|---|---|
| [`docs/INDEX.md`](docs/INDEX.md) | Documentation map — start here |
| [`docs/api/API_REFERENCE.md`](docs/api/API_REFERENCE.md) | All endpoints, auth requirements, request/response schemas |
| [`docs/api/SIGNALR_GUIDE.md`](docs/api/SIGNALR_GUIDE.md) | SignalR hub, events, payloads, reconnect flow |
| [`docs/GAME_RULES.md`](docs/GAME_RULES.md) | Move win matrix, scoring, game modes |
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | Backend layer diagram and component registry |
| [`docs/DATABASE.md`](docs/DATABASE.md) | All tables, columns, indexes, enum mappings |
| [`docs/adr/README.md`](docs/adr/README.md) | Architecture Decision Records index |
| [`docs/UI_PLAN.md`](docs/UI_PLAN.md) | Frontend architecture decisions, routing, state plan |

## API Versioning

The backend exposes `/v1/...` (frozen, simple PVE only) and `/v2/...` (full game lifecycle). The UI must target **v2** for all new features. The v1 surface stays live but must not be extended.

## General instructions for contributing to the API or UI are in their respective `AGENTS.md` files. Please read those before starting work on either project. For cross-cutting changes (e.g. database schema, shared docs), follow the instructions in this root `AGENTS.md`.
- When making cross-cutting changes, update the relevant documentation in `docs/` and link to it from the API/UI `AGENTS.md` files.
- For database schema changes, update `docs/DATABASE.md` with the new table/column/index definitions, and add a new migration in the API project. Do not modify existing tables/columns if possible; instead, add new ones and migrate data as needed.
- For shared architectural decisions, add a new ADR in `docs/adr/` and link to it from both API and UI `AGENTS.md` files. Make sure to explain the rationale and implications for both backend and frontend development.
- For shared API contracts (e.g. request/response schemas), update the API project and then reflect those changes in the API reference documentation. If the change affects the UI, also update the UI plan and state management sections in `docs/UI_PLAN.md`.
- Always ensure that any cross-cutting changes maintain backward compatibility where possible, especially for the API. If breaking changes are necessary, document them clearly in the API reference and communicate them to the frontend team.
- For any new features that span both API and UI, create a new section in the relevant documentation files outlining the feature, its implementation details, and any necessary coordination between backend and frontend development.
- When in doubt about where to document a change or how to coordinate between API and UI, ALWAYS communicate with the user and ASK clarifying questions before proceeding.