# ADR-0001: Five-Layer Solution Structure

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

A multiplayer game API requires clear separation between the domain model, business logic, external contracts, and infrastructure concerns. Without explicit boundaries, teams tend to mix HTTP models with domain entities, leading to tight coupling that makes testing and evolution painful.

## Decision

Split the solution into five projects with strictly enforced, one-directional dependency rules:

- `RPSSL.Core` — pure domain (entities, enums, game rules, DTOs). Zero external dependencies.
- `RPSSL.Infrastructure` — shared contracts (interfaces + request/response models) consumed by both `Api` and `Application`.
- `RPSSL.Application` — all service implementations, repositories, external HTTP clients.
- `RPSSL.Api` — HTTP controllers, SignalR hub, middleware, hosted services.
- `RPSSL.Api.AppConfiguration` — Keycloak JWT auth and authorization policy wiring.

Allowed edges: `Api → Application`, `Api → Infrastructure`, `Application → Infrastructure`, `Application → Core`, `Infrastructure → Core`. No other edges are permitted.

## Alternatives Considered

**Two-layer (Api + Core)**: Simple to start but collapses separation. Controllers end up embedding SQL queries or business logic leaks into entities.

**Three-layer (Api + Application + Core, no Infrastructure)**: Loses the shared contract layer. The API project would need to reference Application to obtain interfaces, which risks circular dependencies.

**Full DDD (Aggregate Roots, Domain Events)**: Appropriate for complex domains with strong invariants spanning multiple entities. RPSSL's domain is straightforward enough that the overhead of aggregates and domain events would not pay off.

## Consequences

**Positive**:
- Controllers can be tested in isolation using mocks of facade interfaces only.
- `RPSSL.Core` has zero framework dependencies — domain logic unit tests are fast and agnostic to ASP.NET Core.
- The contract layer allows Api and Application to evolve independently within their boundaries.

**Negative**:
- Adding a new service requires touching four files (DTO in Core, interface in Infrastructure, implementation in Application, DI registration) instead of two.
- New developers must internalise the boundary rules before contributing effectively.
