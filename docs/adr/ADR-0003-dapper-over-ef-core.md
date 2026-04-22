# ADR-0003: Dapper Over EF Core

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [Database](../DATABASE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

The project needs a PostgreSQL data access layer. The main options are EF Core (ORM with migrations) and Dapper (micro-ORM with raw SQL). The schema is designed up front and is relatively stable; performance and SQL transparency are priorities.

## Decision

Use **Dapper** with raw SQL and **Npgsql** as the PostgreSQL driver. All SQL lives in repository methods inside `RPSSL.Application/Data/Database/Repositories/`. There are no ORM-managed migrations; schema changes are applied via numbered SQL scripts in `scripts/sql_scripts/`.

## Alternatives Considered

**EF Core with Migrations**: Excellent for rapid iteration on the schema and for teams unfamiliar with SQL. The automatic migration system adds complexity (migration files, model snapshots, concurrency tokens) and sometimes generates non-optimal SQL. EF Core's change tracker adds overhead that is unnecessary for a read-heavy leaderboard query or a real-time round resolution path.

**EF Core with raw SQL (no migrations)**: The worst of both worlds — EF Core dependency without the migration benefit, and still requires Dapper-like discipline for all queries.

**NHibernate / other ORMs**: Heavier than EF Core with a steeper learning curve. Not considered.

## Consequences

**Positive**:
- SQL is explicit, reviewable, and optimisable. Complex queries (e.g. `vw_leaderboard` join) are written exactly as intended.
- No ORM migration state to manage or reconcile.
- Dapper's performance overhead is minimal (thin wrapper over ADO.NET).
- Repository integration tests use Testcontainers with a real PostgreSQL instance, catching real constraint violations (e.g. duplicate move unique constraint).

**Negative**:
- Schema changes require manual SQL scripts and coordination — no `dotnet ef migrations add` shortcut.
- Column renames or type changes must be updated in both the SQL script and the corresponding C# entity manually.
- No automatic lazy loading or change tracking; developers must explicitly load related entities.
