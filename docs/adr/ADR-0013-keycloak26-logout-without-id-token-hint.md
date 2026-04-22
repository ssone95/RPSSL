# ADR-0013: Keycloak 26 logout via manual redirect without `id_token_hint`

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [UI Plan](../UI_PLAN.md) · [Deployment](../DEPLOYMENT.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Frontend team

---

## Context

`react-oidc-context` / `oidc-client-ts` implements logout by calling `auth.signoutRedirect()`, which redirects the browser to Keycloak's end-session endpoint and automatically appends the stored ID token as `id_token_hint`:

```http
GET /realms/rpsls/protocol/openid-connect/logout
  ?id_token_hint=<id-token>
  &post_logout_redirect_uri=http://localhost:5173/
```

Keycloak 26 (tagged `latest` in `docker-compose.yml`) introduced stricter validation of `id_token_hint`. It rejects the hint with **"Invalid parameter: id_token_hint"** when the server-side session referenced by the token's `sid` claim has already expired or does not precisely match an active session — a common situation after idle time or token refresh cycles.

The result was that every logout attempt landed on a Keycloak error screen instead of redirecting back to the application.

---

## Decision

**Bypass `signoutRedirect` and perform a two-step manual logout in `useCurrentUser.logout()`:**

1. Call `auth.removeUser()` — removes all OIDC state from memory and `localStorage` (access token, ID token, refresh token, user profile). After this call the application treats the user as unauthenticated.
2. Redirect the browser directly to Keycloak's end-session endpoint with only `client_id` and `post_logout_redirect_uri` — **no `id_token_hint`**:

```http
GET /realms/rpsls/protocol/openid-connect/logout
  ?client_id=rpsls-ui
  &post_logout_redirect_uri=http://localhost:5173/
```

Keycloak 26 fully supports this form; it uses its own session cookie (`AUTH_SESSION_ID`) to identify and terminate the active SSO session, making `id_token_hint` unnecessary for server-side session termination.

The implementation lives exclusively in `src/hooks/useCurrentUser.ts`. No other file is changed.

---

## Alternatives Considered

### Pass `id_token_hint` explicitly via `signoutRedirect` options

`oidc-client-ts` reads the hint from the stored ID token. Passing it explicitly does not change the underlying problem — Keycloak still rejects it when the session has expired. Rejected.

### Pin Keycloak to an older image tag (< 26)

Avoids the issue in the short term but introduces version drift and defers addressing the root cause. Keycloak 26 is the current stable release; fighting it rather than adapting is not sustainable. Rejected.

### Skip server-side logout (clear tokens locally only)

`auth.removeUser()` alone clears local state but leaves the Keycloak SSO session alive. A second browser tab or any other client sharing the same SSO session would remain authenticated. Rejected.

### Configure Keycloak to accept expired `id_token_hint`

Keycloak 26 does not expose a per-realm knob to relax `id_token_hint` validation. Rejected.

---

## Consequences

**Positive**
- Logout works correctly on Keycloak 26 (`latest`) with no error screen.
- Server-side SSO session is properly terminated via the end-session endpoint.
- Local OIDC state (tokens, user profile) is cleared before the redirect, so no stale tokens remain in `localStorage`.
- The fix is isolated to a single hook — one function, eight lines.

**Negative**
- `id_token_hint` is not sent, so Keycloak cannot perform OIDC Front-Channel Logout notification to other registered clients. For the current single-client deployment this has no practical impact.
- If Keycloak is later downgraded below version 26, the `client_id`-only form continues to work (it was always valid), so there is no regression risk.
