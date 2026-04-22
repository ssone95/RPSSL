# RPSSL Documentation Index

> **Navigation**: [Project README](../README.md) · [Browser Docs](index.html)

Welcome to the RPSSL (Rock-Paper-Scissors-Spock-Lizard) documentation. This Markdown index is the canonical map of every `docs/**/*.md` and `docs/**/*.html` file. The browser-friendly companion entry point is [index.html](index.html).

---

## Start Here

| Document | Description |
|----------|-------------|
| [../README.md](../README.md) | Repository landing page with mission, quick start, architecture briefing, product direction, and primary documentation links |
| [INDEX.md](INDEX.md) | Canonical Markdown map of the documentation suite |
| [index.html](index.html) | Browser card view of the main docs and diagrams |

---

## For Gameplay, Product, and QA

| Document | Description |
|----------|-------------|
| [GAMEPLAY_PLAN.md](GAMEPLAY_PLAN.md) | Behavioral lifecycle contract for start, join, room, leave, refresh, reconnect, and abort flows |
| [GAME_RULES.md](GAME_RULES.md) | Canonical move matrix, scoring, game modes, timers, and one-active-game rule |

---

## For Frontend / Client Developers

| Document | Description |
|----------|-------------|
| [UI_PLAN.md](UI_PLAN.md) | Frontend architecture plan, routes, state model, auth, SignalR ownership, and UI constraints |
| [UI_PLAN_TASKS.md](UI_PLAN_TASKS.md) | Frontend implementation checklist mapped to the UI plan |
| [api/API_REFERENCE.md](api/API_REFERENCE.md) | v1/v2 HTTP endpoints, auth requirements, request/response schemas, validation, and errors |
| [api/SIGNALR_GUIDE.md](api/SIGNALR_GUIDE.md) | SignalR hub URL, client methods, server events, payloads, and reconnect flow |

---

## For Backend Developers

| Document | Description |
|----------|-------------|
| [ARCHITECTURE.md](ARCHITECTURE.md) | Five-layer solution structure, dependency rules, component registry, and request lifecycle trace |
| [DEVELOPER_GUIDE.md](DEVELOPER_GUIDE.md) | Local setup, Keycloak config, build/test commands, code conventions, and feature checklist |
| [BACKEND_PLAN.md](BACKEND_PLAN.md) | Backend implementation plan for API, services, repositories, timers, and realtime behavior |
| [BACKEND_PLAN_TASKS.md](BACKEND_PLAN_TASKS.md) | Backend execution checklist mapped to the backend plan |

---

## For Database and Data Maintainers

| Document | Description |
|----------|-------------|
| [DATABASE.md](DATABASE.md) | Current table, column, index, view, enum, and seed-data reference |
| [DB_SCHEMA_PLAN.md](DB_SCHEMA_PLAN.md) | Database schema design plan and rationale |
| [DB_SCHEMA_TASKS.md](DB_SCHEMA_TASKS.md) | Database schema execution checklist |

---

## For Operations and Local Environment

| Document | Description |
|----------|-------------|
| [DEPLOYMENT.md](DEPLOYMENT.md) | Docker Compose, Keycloak configuration, API settings, health checks, and reset procedures |

---

## For Documentation Maintainers

| Document | Description |
|----------|-------------|
| [DOCUMENTATION_PLAN.md](DOCUMENTATION_PLAN.md) | Documentation suite principles, audience model, and planned artifacts |
| [DOCUMENTATION_PLAN_TASKS.md](DOCUMENTATION_PLAN_TASKS.md) | Documentation execution checklist |

---

## Interactive Diagrams and HTML Views

Open these directly in a browser; they are self-contained and require no build step.

| Diagram | Description |
|---------|-------------|
| [diagrams/architecture-layers.html](diagrams/architecture-layers.html) | Interactive view of the backend layer structure and dependency direction |
| [diagrams/er-diagram.html](diagrams/er-diagram.html) | Interactive entity-relationship diagram for the database schema |
| [diagrams/api-overview.html](diagrams/api-overview.html) | Filterable endpoint overview by version, method, and auth level |
| [diagrams/signalr-flow.html](diagrams/signalr-flow.html) | Interactive realtime sequence diagrams for gameplay and reconnect flows |
| [diagrams/move-matrix.html](diagrams/move-matrix.html) | Interactive RPSSL move win/loss/draw matrix |

---

## Architecture Decision Records

| ADR | Decision |
|-----|----------|
| [ADR-0001](adr/ADR-0001-five-layer-solution-structure.md) | Five-layer solution structure |
| [ADR-0002](adr/ADR-0002-result-pattern-over-exceptions.md) | Result\<T\> pattern over exceptions |
| [ADR-0003](adr/ADR-0003-dapper-over-ef-core.md) | Dapper over EF Core |
| [ADR-0004](adr/ADR-0004-keycloak-for-authentication.md) | Keycloak for authentication |
| [ADR-0005](adr/ADR-0005-int-pk-plus-uuid-external-id.md) | Int PK + UUID external ID on every table |
| [ADR-0006](adr/ADR-0006-once-per-request-user-sync.md) | Once-per-request user sync via middleware |
| [ADR-0007](adr/ADR-0007-signalr-hub-context-items.md) | SignalR hub with Context.Items for player identity |
| [ADR-0008](adr/ADR-0008-facade-pattern-at-controller-boundary.md) | Facade pattern at controller boundary |
| [ADR-0009](adr/ADR-0009-testcontainers-for-repository-tests.md) | Testcontainers for repository integration tests |
| [ADR-0010](adr/ADR-0010-no-v2-suffix-in-code-artifacts.md) | No V2 suffix in any code artifact |
| [ADR-0011](adr/ADR-0011-build-time-env-config.md) | Build-time environment configuration for the React UI |
| [ADR-0012](adr/ADR-0012-map-inbound-claims-false.md) | Disable inbound JWT claim mapping (`MapInboundClaims = false`) |
| [ADR-0013](adr/ADR-0013-keycloak26-logout-without-id-token-hint.md) | Keycloak 26 logout via manual redirect without `id_token_hint` |

### ADR Index

| Document | Description |
|----------|-------------|
| [adr/README.md](adr/README.md) | Architecture Decision Records index with status and date |

### Documentation suite disclaimer:
> ** Docs & Diagrams were generated by AI following the plans and contracts in the documentation suite. IT was generated using the Spec/Plan-driven approach (see *_PLAN.md_ and *_PLAN_TASKS.md_ files for reference).**