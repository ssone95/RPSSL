# ADR-0010: No V2 Suffix in Any Code Artifact

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [API Reference](../api/API_REFERENCE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

The original codebase used a `V2` suffix on class names, file names, DTOs, and namespaces (e.g. `GameV2Dto`, `GameV2Requests`, `GamesControllerV2Tests`) to distinguish the new authenticated API surface from the legacy v1 quickplay. This pattern was inherited from an early scaffolding decision.

## Decision

Remove all `V2` suffixes from all code artifacts:

- DTOs: `GameV2Dto` → `GameDto`, live in `RPSSL.Core/DTOs/Game/`.
- Request models: `GameV2Requests.cs` → `GameRequests.cs`, live in `RPSSL.Infrastructure/Models/Game/Requests/`.
- Test files: `GamesControllerV2Tests.cs` → `GamesControllerTests.cs`, namespaces updated accordingly.
- No class, interface, enum, namespace, or file name carries a version suffix.

API versioning is expressed exclusively via **URL path segment** (`/v1/`, `/v2/`). The controller folder structure (`Controllers/v1/`, `Controllers/v2/`) is the single place where the version appears in the codebase.

## Alternatives Considered

**Keep V2 suffix**: Simple — no migration needed. But it pollutes every import statement, confuses new developers who see `GameDto` and `GameV2Dto` coexisting, and will require a `V3` suffix if a new API version is introduced.

**Namespace-based versioning (e.g. `RPSSL.Application.V2.Services`)**: Moves the version into the namespace rather than the class name. Still pollutes imports and grows multiplicatively with versions.

**Feature folders**: Group files by feature rather than layer (e.g. `Features/Games/`). A valid alternative that avoids version naming. Not adopted here because the five-layer structure (ADR-0001) was already established and is more familiar.

## Consequences

**Positive**:
- Class names are version-neutral — adding a v3 endpoint does not require renaming existing classes.
- Imports are cleaner — `using RPSSL.Core.DTOs.Game` rather than `using RPSSL.Core.DTOs.V2`.
- Onboarding is simpler — there is one `GameDto`, not `GameDto` and `GameV2Dto`.

**Negative**:
- One-time migration effort: all files renamed, namespaces updated, tests fixed.
- Git history shows the rename churn — use `git log --follow` to trace file history across the rename.
