# Documentation Plan Tasks: RPSSL

> **Navigation**: [Index](INDEX.md) · [Documentation Plan](DOCUMENTATION_PLAN.md) · [Architecture](ARCHITECTURE.md) · [Developer Guide](DEVELOPER_GUIDE.md)

Tracks every deliverable from `DOCUMENTATION_PLAN.md`. Each task references the plan section that defines its scope.

Legend: `[x]` done · `[ ]` pending · `(doc)` Markdown artifact · `(html)` HTML diagram artifact.

---

## Phase I — Architecture Documentation

### I.1 Architecture Overview *(plan §1)*

- [x] **I.1.1 (doc)** Create `docs/ARCHITECTURE.md` with §1.1 layer diagram (Mermaid `graph TD`), §1.2 request-lifecycle narrative for `POST /v2/games/pve`, and §1.3 component registry table *(plan §1.1–1.3)*.
- [x] **I.1.2 (html)** Create `docs/diagrams/architecture-layers.html` — self-contained interactive layer diagram with hover tooltips. Uses Mermaid.js from CDN *(plan §1.1, §8)*.

---

## Phase II — Developer Onboarding Guide

### II.1 Developer Guide *(plan §2)*

- [x] **II.1.1 (doc)** Create `docs/DEVELOPER_GUIDE.md` §2.1 Prerequisites and §2.2 Local Environment Setup (docker compose + healthcheck + DB init + run API) *(plan §2.1–2.2)*.
- [x] **II.1.2 (doc)** Add §2.3 Keycloak Configuration to `DEVELOPER_GUIDE.md` (realm, clients, roles, dev-token curl) *(plan §2.3)*.
- [x] **II.1.3 (doc)** Add §2.4 Configuration Reference table to `DEVELOPER_GUIDE.md` (every `appsettings.json` key, type, default, consequence of missing) *(plan §2.4)*.
- [x] **II.1.4 (doc)** Add §2.5 Build/Test/Coverage, §2.6 Code Conventions summary, §2.7 New-Feature Checklist, §2.8 DB Migration Workflow to `DEVELOPER_GUIDE.md` *(plan §2.5–2.8)*.

---

## Phase III — Database Documentation

### III.1 Database Reference *(plan §3)*

- [x] **III.1.1 (doc)** Create `docs/DATABASE.md` with §3.1 Mermaid `erDiagram` code block (all tables, FKs, column types), §3.2 table reference, §3.3 views, §3.4 seed data, §3.5 enum mapping table *(plan §3.1–3.5)*.
- [x] **III.1.2 (html)** Create `docs/diagrams/er-diagram.html` — self-contained interactive ER diagram rendered via Mermaid.js `erDiagram`. Includes all tables, FK arrows, and column annotations *(plan §3.1, §8)*.

---

## Phase IV — API Reference

### IV.1 API Reference Document *(plan §4)*

- [x] **IV.1.1 (doc)** Create `docs/api/API_REFERENCE.md` §4.1 Authentication (Keycloak PKCE + password grant, token structure, Bearer header) *(plan §4.1)*.
- [x] **IV.1.2 (doc)** Add §4.2 Versioning policy, §4.3 v1 endpoint table, and §4.4 full v2 endpoint table (Auth, Users, Players, Games, Leaderboard, Admin — all routes and methods matching the actual OpenAPI spec) to `API_REFERENCE.md` *(plan §4.2–4.4)*.
- [x] **IV.1.3 (doc)** Add §4.5 Request/Response schema section (per endpoint: JSON body schema with all fields, types, validation rules from FluentValidation, example payloads for both request and response) to `API_REFERENCE.md` *(plan §4.5)*.
- [x] **IV.1.4 (doc)** Add §4.6 Error format envelope and full error-code table to `API_REFERENCE.md` *(plan §4.6)*.

### IV.2 Swagger Snapshot & Capture Script *(plan §4.7)*

- [x] **IV.2.1 (script)** Create `scripts/capture-swagger.sh` — calls `GET {RPSSL_API_URL}/swagger/v2/swagger.json`, pretty-prints the JSON with `jq`, writes to `docs/api/swagger-snapshot.json`. Use `RPSSL_API_URL=http://localhost:5144` for the checked-in launch profile. Document the capture step in `DEVELOPER_GUIDE.md §5` *(plan §4.7)*.
- [x] **IV.2.2 (doc)** Save the current swagger JSON (provided by the user) as the initial `docs/api/swagger-snapshot.json` *(plan §4.7)*.

### IV.3 API Overview HTML *(plan §4.8)*

- [x] **IV.3.1 (html)** Create `docs/diagrams/api-overview.html` — self-contained page with an interactive endpoint tree. Columns: Version, Method, Route, Auth, Description. Client-side filters for version, HTTP method, and auth level. No JS library — plain HTML+CSS+JS *(plan §4.8, §8)*.

---

## Phase V — SignalR Integration Guide

### V.1 SignalR Guide *(plan §5)*

- [x] **V.1.1 (doc)** Create `docs/api/SIGNALR_GUIDE.md` §5.1 Connection (hub URL, JWT auth, connection lifecycle) and §5.2 Client→Server method table *(plan §5.1–5.2)*.
- [x] **V.1.2 (doc)** Add §5.3 Server→Client events table, §5.4 PVE + PVP sequence diagrams (Mermaid `sequenceDiagram`), §5.5 Reconnect Flow, §5.6 Move Secrecy to `SIGNALR_GUIDE.md` *(plan §5.3–5.6)*.
- [x] **V.1.3 (html)** Create `docs/diagrams/signalr-flow.html` — self-contained interactive sequence diagrams for PVE and PVP flows rendered via Mermaid.js. Tabs to switch between the two flows *(plan §5.4, §8)*.

---

## Phase VI — Game Rules Reference

### VI.1 Game Rules *(plan §6)*

- [x] **VI.1.1 (doc)** Create `docs/GAME_RULES.md` §6.1 Moves, §6.2 full 5×5 win matrix (Markdown table with flavor text), §6.3 Scoring rules, §6.4 Mode comparison table *(plan §6.1–6.4)*.
- [x] **VI.1.2 (html)** Create `docs/diagrams/move-matrix.html` — self-contained interactive 5×5 grid. Hovering a cell highlights the winning move and shows the flavor-text reason. No JS library — plain HTML+CSS+JS *(plan §6.2, §8)*.

---

## Phase VII — Deployment Guide

### VII.1 Deployment Documentation *(plan §7)*

- [x] **VII.1.1 (doc)** Create `docs/DEPLOYMENT.md` §7.1 Docker Compose service map and commands, §7.2 Keycloak auto-import and admin console, §7.3 API configuration reference, §7.4 Adding API to docker-compose (Dockerfile stub), §7.5 Health endpoints *(plan §7.1–7.5)*.

---

## Phase VIII — Architecture Decision Records

### VIII.1 ADR Infrastructure *(plan §8)*

- [x] **VIII.1.1 (doc)** Create `docs/adr/` directory and `docs/adr/README.md` explaining the ADR format and index of all records *(plan §8.1)*.
- [x] **VIII.1.2 (doc)** Write `ADR-0001-five-layer-solution-structure.md` — five-project split, dependency rules, why `Infrastructure` is the contract layer *(plan §8.2)*.
- [x] **VIII.1.3 (doc)** Write `ADR-0002-result-pattern-over-exceptions.md` — `Result<T>`, no business exceptions, controller pattern *(plan §8.2)*.
- [x] **VIII.1.4 (doc)** Write `ADR-0003-dapper-over-ef-core.md` — raw SQL rationale, no ORM migrations, Testcontainers for integration tests *(plan §8.2)*.
- [x] **VIII.1.5 (doc)** Write `ADR-0004-keycloak-for-authentication.md` — Keycloak OIDC, realm `rpsls`, JWT bearer, service account for user sync *(plan §8.2)*.
- [x] **VIII.1.6 (doc)** Write `ADR-0005-int-pk-plus-uuid-external-id.md` — surrogate int for internal joins, UUID for external API exposure, no nullable FKs except two documented exceptions *(plan §8.2)*.
- [x] **VIII.1.7 (doc)** Write `ADR-0006-once-per-request-user-sync.md` — `UserSyncMiddleware`, `ICurrentUserContext`, why per-service sync was rejected *(plan §8.2)*.
- [x] **VIII.1.8 (doc)** Write `ADR-0007-signalr-hub-context-items.md` — single sync in `OnConnectedAsync`, `Context.Items` for player identity, alternatives considered *(plan §8.2)*.
- [x] **VIII.1.9 (doc)** Write `ADR-0008-facade-pattern-at-controller-boundary.md` — entity-to-DTO mapping in facades, why entities must not cross the boundary *(plan §8.2)*.
- [x] **VIII.1.10 (doc)** Write `ADR-0009-testcontainers-for-repository-tests.md` — real PostgreSQL via Testcontainers, `[DoNotParallelize]`, `MockSetup` pattern *(plan §8.2)*.
- [x] **VIII.1.11 (doc)** Write `ADR-0010-no-v2-suffix-in-code-artifacts.md` — URL-segment versioning only, class/file names are version-neutral, migration from V2 names *(plan §8.2)*.
- [x] **VIII.1.12 (doc)** Write `ADR-0011-build-time-env-config.md` — frontend build/runtime environment handling *(plan §8.2)*.
- [x] **VIII.1.13 (doc)** Write `ADR-0012-map-inbound-claims-false.md` — raw JWT claim names preserved in ASP.NET Core auth *(plan §8.2)*.
- [x] **VIII.1.14 (doc)** Write `ADR-0013-keycloak26-logout-without-id-token-hint.md` — Keycloak 26 logout compatibility *(plan §8.2)*.

---

## Phase IX — Index & Navigation

### IX.1 Documentation Index *(plan §10)*

- [x] **IX.1.1 (doc)** Create `docs/INDEX.md` — entry-point file listing every doc with one-line summary and relative link *(plan §10)*.
- [x] **IX.1.2 (html)** Create `docs/index.html` — self-contained card-layout page linking to all docs and all HTML diagrams. No external dependencies *(plan §10, §9)*.

---

## Phase X — Cross-Cutting

### X.1 Linkage & Review

- [x] **X.1.1** Verify all relative links in every `.md` file resolve correctly (no broken anchors).
- [x] **X.1.2** Verify all five HTML files open from `file://` and Mermaid diagrams render (CDN reachable check in browser console).
- [x] **X.1.3** Update `AGENTS.md` with a pointer to `docs/INDEX.md` and the living-document update policy from `DOCUMENTATION_PLAN.md §Appendix B`.
- [x] **X.1.4** Update `DOCUMENTATION_PLAN_TASKS.md` itself — mark all tasks `[x]` after final review pass.
