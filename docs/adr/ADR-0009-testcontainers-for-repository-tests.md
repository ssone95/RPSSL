# ADR-0009: Testcontainers for Repository Integration Tests

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [Database](../DATABASE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

Repository methods use raw SQL and Dapper. Mocking the database for repository tests would test the mock, not the real SQL. Unique constraints, check constraints, cascade deletes, and view definitions can only be verified against a real PostgreSQL instance.

## Decision

Repository integration tests in `RPSSL.Application.Tests/Repositories/` use **Testcontainers for .NET** to spin up a real PostgreSQL container per test class. The container applies `DB_INIT_PG.sql` on startup and is torn down after all tests in the class complete.

All repository test classes are decorated with `[DoNotParallelize]` to prevent concurrent Testcontainer port conflicts on the same CI machine.

Unit tests (service layer) use **Moq** with the `MockSetup` inner-class pattern — no containers, no real DB.

## Alternatives Considered

**SQLite in-memory**: Fast but does not support PostgreSQL-specific features (`uuid`, `gen_random_uuid()`, `timestamptz`, partial indexes, advisory locks). Many constraints and the `vw_leaderboard` view would not be testable.

**Shared PostgreSQL instance (local or CI)**: Requires external setup, causes flaky tests when multiple CI jobs share state, and makes the test suite non-portable.

**Mocking `IDbConnection`**: Tests the mock, not the SQL. A typo in a column name would only be caught at runtime against the real DB.

**EF Core In-Memory provider**: Only applicable if EF Core were used (it is not per ADR-0003).

## Consequences

**Positive**:
- Real PostgreSQL constraints are tested: unique violations, FK violations, check constraint violations (e.g. `ck_round_moves_no_move_is_loss`).
- The `vw_leaderboard` view is tested against a real view definition.
- Advisory locks (`IAdvisoryLockService`) are tested with real PostgreSQL session locking.
- Tests are fully isolated and reproducible across developer machines and CI.

**Negative**:
- Container startup adds ~3–5 seconds per test class.
- Requires Docker to be running on the developer machine and CI agent.
- `[DoNotParallelize]` means repository tests run sequentially, adding to total test time.
