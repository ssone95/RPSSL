# ADR-0012: Disable Inbound JWT Claim Mapping (`MapInboundClaims = false`)

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [API Reference](../api/API_REFERENCE.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

.NET's `Microsoft.AspNetCore.Authentication.JwtBearer` middleware performs **inbound claim type mapping by default**. When it processes a validated JWT it renames several standard IANA claim names to their `System.Security.Claims.ClaimTypes` long-form URN equivalents before storing them on the `ClaimsPrincipal`:

| JWT claim (raw) | Default mapped key in ClaimsPrincipal |
|-----------------|---------------------------------------|
| `sub` | `http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier` (`ClaimTypes.NameIdentifier`) |
| `email` | `http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress` (`ClaimTypes.Email`) |
| `unique_name` | `http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name` (`ClaimTypes.Name`) |

The `CurrentUser` implementation in `RPSSL.Api/Infrastructure/CurrentUser.cs` reads claims by their raw JWT names (`"sub"`, `"preferred_username"`, `"email"`). With the default mapping in place, `User.FindFirstValue("sub")` returns `null` — the claim is present in the token but stored under `ClaimTypes.NameIdentifier` — causing the exception:

```text
InvalidOperationException: sub claim missing from token.
```

This is a **runtime bug** that only manifests when a real token is presented (not in unit tests where `ICurrentUser` is mocked).

## Decision

Set **`options.MapInboundClaims = false`** on the `JwtBearerOptions` in `RPSSL.Api.AppConfiguration/DependencyInjection.cs`. This disables the rename step entirely: all claim names on the `ClaimsPrincipal` exactly match what appears in the decoded JWT.

```csharp
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.MapInboundClaims = false; // preserve raw JWT claim names
    // ...
});
```

## Alternatives Considered

**Read via `ClaimTypes.NameIdentifier` instead of `"sub"`**: Changes the reading code to use the long URN. Works, but couples the application to .NET's opinionated mapping. Code becomes less readable and any new claim (e.g. `"preferred_username"`) must also be looked up under a different key. Rejected — the raw claim name is the canonical key; the URN mapping is an artifact of the framework.

**Set `NameClaimType = "sub"` in `TokenValidationParameters`**: Already done for `preferred_username` (as `NameClaimType`). This solves `ClaimsPrincipal.Identity.Name` but does not prevent the `sub` → URN rename that affects `FindFirstValue("sub")`. Partial fix only.

**Custom `OnTokenValidated` event to re-add the raw claim**: Add the `"sub"` claim back after remapping. Fragile and duplicative — must be maintained whenever new raw claims are needed. Rejected.

## Consequences

**Positive**:
- Code reads claims by the names they appear in under the JWT spec (`sub`, `preferred_username`, `email`) — no surprise URN lookups.
- `KeycloakClaimsHelper.MapKeycloakRoles` already reads `realm_access` by its raw name — unaffected.
- Consistent with how Keycloak-specific claims (which have no `ClaimTypes` equivalent) are always read by raw name anyway.
- Any future claim added to the Keycloak token is immediately accessible by its JWT name without extra mapping.

**Negative**:
- Code that relies on the long-form URN keys (e.g. `ClaimTypes.Email`) must use the raw `"email"` key instead. `CurrentUser.Email` already uses `ClaimTypes.Email` — this is corrected to `"email"` when `MapInboundClaims = false` (or it can remain as `ClaimTypes.Email` since that value is `"http://..."` and won't match the raw `"email"` — so it silently returns `null`). **Note**: `CurrentUser.Email` must use `"email"` (raw) not `ClaimTypes.Email` (URN) to return the correct value.

> **Related**: [ADR-0004 Keycloak for authentication](ADR-0004-keycloak-for-authentication.md)
