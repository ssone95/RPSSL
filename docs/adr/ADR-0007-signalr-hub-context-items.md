# ADR-0007: SignalR Hub with Context.Items for Player Identity

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [SignalR Guide](../api/SIGNALR_GUIDE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

The `GameHub` needs the current player's `UserId` and `PlayerId` on every hub method call (`JoinGameGroup`, `SubmitMove`, `LeaveGameGroup`). The scoped `ICurrentUserContext` populated by `UserSyncMiddleware` is not available inside SignalR hub invocations (SignalR has its own connection lifetime, separate from the HTTP request pipeline).

## Decision

Override `OnConnectedAsync` in `GameHub` to perform a one-time sync at connection establishment:

1. Call `IUserSyncService.SyncCurrentUserAsync` — provisions the user if new, returns `UserEntity`.
2. Call `IPlayerRepository.GetByUserIdAsync` — resolves the player profile.
3. Store `user.Id` as `Context.Items["UserId"]` and `player?.Id` as `Context.Items["PlayerId"]`.
4. Hub methods read `Context.Items["PlayerId"] as int?` — throw `ForbiddenException("player_not_found")` if null.

This is **Option A** — sync once at connection establishment, store in `Context.Items`.

## Alternatives Considered

**Option B — re-sync on every hub call**: Each hub method calls `IUserSyncService.SyncCurrentUserAsync` independently. Correct but expensive: a 5-round game with two moves per round = 10 hub calls × 1 DB upsert = 10 unnecessary upserts per connection.

**Option C — pass player ID from client**: Client sends `playerId` as a parameter to each hub method. The server verifies the ID against the JWT sub. Simpler server code but violates the principle that the client should never supply its own identity — it can be spoofed.

**Option D — use a custom SignalR filter**: ASP.NET Core SignalR supports `IHubFilter`. Could inject `ICurrentUserContext` into the filter and populate it before each hub method. More complex setup; `Context.Items` achieves the same result with less code.

## Consequences

**Positive**:
- Exactly one DB sync per WebSocket connection (not per hub method).
- Hub methods are simple reads from `Context.Items` — no async identity resolution.
- If the user has no player profile, `Context.Items["PlayerId"]` is null and hub methods return a clear `player_not_found` error immediately.

**Negative**:
- If the player's profile is created or suspended after the WebSocket connection is established, the hub will use stale data until the connection is dropped and re-established.
- `Context.Items` is an untyped dictionary — string keys are magic values and must be kept consistent.
