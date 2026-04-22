# ADR-0004: Keycloak for Authentication

> **Navigation**: [ADR Index](README.md) · [Docs Index](../INDEX.md) · [Architecture](../ARCHITECTURE.md) · [Deployment](../DEPLOYMENT.md)

**Status**: Accepted
**Date**: 2026-04-24
**Deciders**: Backend team

## Context

The system needs user authentication, registration, and role management. The API must validate tokens on every request and must be able to provision new users (sync profile data) without storing passwords itself.

## Decision

Use **Keycloak** as the external OIDC/OAuth2 identity provider. The API validates JWT bearer tokens issued by Keycloak. User provisioning (first-time sync) uses the Keycloak Admin REST API via a service account (`rpsls-api-admin` client with client-credentials grant).

Roles (`rpsls-user`, `rpsls-admin`) are stored as Keycloak realm roles and mapped to `ClaimTypes.Role` at token validation time via `KeycloakClaimsHelper`. Controllers reference policy names (`RpsslPolicies.RequireUser`, `RpsslPolicies.RequireAdmin`) rather than role strings.

The realm configuration is version-controlled as `Docker/keycloak/realms/rpsls-realm.json` and auto-imported on container start.

## Alternatives Considered

**ASP.NET Core Identity (local)**: Stores credentials in the application database. Simpler for a single-service setup. Does not scale well when a separate UI client needs SSO, and requires building registration, password reset, and MFA flows from scratch.

**Auth0 / Okta (SaaS)**: Managed identity providers with strong feature sets. Introduces an external SaaS dependency and cost. Keycloak is self-hosted and free, which is appropriate for this project's context.

**Simple API-key auth**: Not suitable for a user-facing game with per-user identity, leaderboards, and admin actions.

## Consequences

**Positive**:
- No password storage in the application database.
- Registration, password reset, and MFA are handled by Keycloak.
- The `external_id` column (`users.external_id = Keycloak sub`) means the API can switch identity providers by updating only the sync service.
- Realm JSON is in source control — the full auth configuration is reproducible.

**Negative**:
- Keycloak is a heavy dependency (Docker image ~600 MB).
- Local development requires the Keycloak container to be running before the API starts.
- The Keycloak Admin API calls add latency to first-time user registration — mitigated by the once-per-request sync pattern (ADR-0006).
