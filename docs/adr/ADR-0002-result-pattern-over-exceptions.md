# ADR-0002: Result Pattern Over Exceptions

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

Business errors (game not found, player suspended, duplicate move) need to be communicated from service layer to controller layer. Using exceptions for control flow is expensive and hides the expected error paths from the type system.

## Decision

All service methods return `Result<T>` rather than throwing for business errors:

```csharp
Result<T>.Success(value)   // IsSuccess=true, Value set
Result<T>.Failure("msg")   // IsSuccess=false, ErrorMessage set
```

Controllers check `result.IsSuccess` and map to appropriate HTTP status codes. Exceptions are reserved for infrastructure faults (database unreachable, network error) which are caught by `GlobalErrorHandler` middleware and returned as `500`.

## Alternatives Considered

**Exception-based**: Natural for C#, but exceptions used for control flow are 10–100x slower than value returns, obscure expected error paths, and require callers to remember to catch every specific type.

**OneOf / Discriminated Union libraries**: More expressive than `Result<T>` (can encode multiple error types). Adds a dependency and a learning curve for the team. `Result<T>` is sufficient for the current error surface.

**Problem Details (RFC 9457)**: An HTTP-level concern, not a service-layer concern. The controller can translate `Result<T>` into Problem Details responses without changing the service contract.

## Consequences

**Positive**:
- Expected error paths are visible in method signatures — callers cannot ignore them.
- No exception overhead for common business validation failures.
- Services are easier to unit test: just assert on `result.IsSuccess` and `result.ErrorMessage`.

**Negative**:
- Callers must always check `result.IsSuccess` — forgetting to check and using `result.Value` directly will throw at runtime.
- Infrastructure errors (thrown exceptions) still need the `GlobalErrorHandler` safety net.
