# ADR Index — RPSSL

> **Navigation**: [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md)

Architecture Decision Records (ADRs) capture significant technical decisions made in the RPSSL project — why each decision was made, what alternatives were rejected, and what the consequences are.

ADRs are immutable once **Accepted**. If a decision is reversed, a new ADR is written that supersedes the old one; the old ADR is updated to **Superseded** status.

---

## Format

Each ADR file is named `ADR-NNNN-short-title.md` and contains:

```markdown
# ADR-NNNN: Title
Status · Date · Deciders
## Context — what forced a decision
## Decision — what was decided
## Alternatives Considered — what was rejected and why
## Consequences — positive and negative outcomes
```

---

## Record Index

| # | Title | Status | Date |
|---|-------|--------|------|
| [0001](ADR-0001-five-layer-solution-structure.md) | Five-layer solution structure | Accepted | 2026-04-24 |
| [0002](ADR-0002-result-pattern-over-exceptions.md) | Result pattern over exceptions | Accepted | 2026-04-24 |
| [0003](ADR-0003-dapper-over-ef-core.md) | Dapper over EF Core | Accepted | 2026-04-24 |
| [0004](ADR-0004-keycloak-for-authentication.md) | Keycloak for authentication | Accepted | 2026-04-24 |
| [0005](ADR-0005-int-pk-plus-uuid-external-id.md) | Int PK + UUID external ID on every table | Accepted | 2026-04-24 |
| [0006](ADR-0006-once-per-request-user-sync.md) | Once-per-request user sync via middleware | Accepted | 2026-04-24 |
| [0007](ADR-0007-signalr-hub-context-items.md) | SignalR hub with Context.Items for player identity | Accepted | 2026-04-24 |
| [0008](ADR-0008-facade-pattern-at-controller-boundary.md) | Facade pattern at controller boundary | Accepted | 2026-04-24 |
| [0009](ADR-0009-testcontainers-for-repository-tests.md) | Testcontainers for repository integration tests | Accepted | 2026-04-24 |
| [0010](ADR-0010-no-v2-suffix-in-code-artifacts.md) | No V2 suffix in any code artifact | Accepted | 2026-04-24 |
| [0011](ADR-0011-build-time-env-config.md) | Build-time environment configuration for the React UI | Accepted | 2026-04-24 |
| [0012](ADR-0012-map-inbound-claims-false.md) | Disable inbound JWT claim mapping (`MapInboundClaims = false`) | Accepted | 2026-04-24 |
| [0013](ADR-0013-keycloak26-logout-without-id-token-hint.md) | Keycloak 26 logout via manual redirect without `id_token_hint` | Accepted | 2026-04-24 |
