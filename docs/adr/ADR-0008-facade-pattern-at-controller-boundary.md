# ADR-0008: Facade Pattern at Controller Boundary

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [API Reference](../api/API_REFERENCE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

Controllers need to orchestrate multiple services (check bans, check active games, start the game, map to DTO) and return the result to the client. Without a coordination layer, this logic ends up in the controller itself — controllers become large, hard to test, and dependent on entities.

## Context (continued)

Entities must never appear in controller code. Controllers must return DTOs from `RPSSL.Core/DTOs/`. The mapping must happen somewhere inside the application boundary.

## Decision

Introduce a **facade service** layer between controllers and lower-level services:

- `IUserFacadeService` — user and player identity reads/writes; returns `MeDto`, `PlayerDto`.
- `IGameFacadeService` — full game lifecycle (start, join, move, state); returns `GameDto`, `LobbyDto`, `JoinResultDto`, `GameStateDto`.
- `IAdminFacadeService` — admin ban and suspend operations; returns `Task`.

Facades:
- Inject lower-level services and repositories.
- Orchestrate multi-step operations (ban-check → active-game-check → start).
- Map entities to DTOs using `IApiUrlBuilder` where needed (join URLs).
- Return `Result<TDto>` — never entities.

Lower-level services (`IGameOrchestrator`, `IGamePersistenceService`, repositories) continue to exchange entities internally.

## Alternatives Considered

**Fat controllers**: All orchestration in the controller. Easy to write initially but impossible to unit-test without mocking all transitive dependencies. Controllers also have access to `HttpContext` which leaks into service logic.

**MediatR / CQRS commands**: Suitable for systems with many discrete commands and queries. Adds a library dependency and indirection (handlers, commands, queries) that is overhead for the current controller count.

**Direct service injection in controllers**: Controllers inject `IGameOrchestrator`, `ILeaderboardRepository`, etc. directly. Causes entity leakage (orchestrator returns entities) and couples the HTTP layer to internal service contracts.

## Consequences

**Positive**:
- Controller unit tests need only one mock (`IGameFacadeService`) instead of 4–6 lower-level mocks.
- Entities never appear in HTTP layer code — DTO shape can evolve independently of entity shape.
- Orchestration logic is in one place, tested as a unit.

**Negative**:
- Three additional interfaces and three additional classes to maintain.
- A new endpoint always requires touching the facade as well as the controller.
