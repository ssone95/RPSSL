# ADR-0006: Once-Per-Request User Sync via Middleware

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [API Reference](../api/API_REFERENCE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

Every authenticated request needs the current user's internal `id` and `guid` from the `users` table. The original implementation called `IUserSyncService.SyncCurrentUserAsync` inside each facade service method, causing 2–5 database calls per request (one per service invoked by the controller).

## Decision

Move user sync to a single `UserSyncMiddleware` that runs once per request after JWT validation:

1. If `HttpContext.User.Identity.IsAuthenticated` is true and `ICurrentUserContext.IsAuthenticated` is false, call `IUserSyncService.SyncCurrentUserAsync` exactly once.
2. Store the result via `ICurrentUserContextSetter.Set(user)` into the scoped `CurrentUserContext`.
3. All services read from the scoped `ICurrentUserContext` (read-only: `UserId`, `UserGuid`, `Username`, `IsAuthenticated`).

`ICurrentUserContextSetter` is only injected by `UserSyncMiddleware`. No service is permitted to inject or call the setter.

The `IsAuthenticated` guard allows tests to pre-populate `ICurrentUserContext` with a `TestCurrentUserContext` stub, bypassing the middleware's sync call entirely without needing to mock `IUserSyncService`.

## Alternatives Considered

**Per-service sync (status quo before this ADR)**: Simple but causes N database upserts per request where N is the number of facades called. In practice, a `POST /v2/Games/pve` request called `SyncCurrentUserAsync` three times (UserFacade, GameFacade, AdminFacade checks).

**Sync via `/v2/Users/me` endpoint only**: Would require clients to always call `/me` first and then pass a session token. Changes the client contract significantly and does not work for SignalR hub calls.

**Action filter**: Runs after routing but before model binding. Cannot be applied universally to all versioned controllers without repeating the filter registration. Middleware is simpler and catches all routes including SignalR.

## Consequences

**Positive**:
- Exactly one DB upsert per authenticated HTTP request.
- Services are simpler — they read from `ICurrentUserContext` without async calls.
- Test isolation improved: controller integration tests register a `TestCurrentUserContext` stub and the middleware never calls `IUserSyncService`.

**Negative**:
- Middleware ordering is critical — `UserSyncMiddleware` must run after `UseRpsslAuthentication()`.
- If `ICurrentUserContext` is accidentally accessed before the middleware runs (e.g. from a custom early middleware), it will throw `InvalidOperationException`.
