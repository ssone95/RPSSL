# AGENTS.md — RPSSL UI Codebase Guide

> 📚 **API contract**: [`docs/api/API_REFERENCE.md`](../docs/api/API_REFERENCE.md) · [OpenAPI snapshot](../docs/api/swagger-snapshot.json)
> 🎮 **Game rules**: [`docs/GAME_RULES.md`](../docs/GAME_RULES.md)
> 📡 **SignalR guide**: [`docs/api/SIGNALR_GUIDE.md`](../docs/api/SIGNALR_GUIDE.md)
> 🗺️ **Full UI plan (architecture decisions, routing, state)**: [`docs/UI_PLAN.md`](../docs/UI_PLAN.md)

## Stack

React 19 · TypeScript strict · Vite 8 · Tailwind CSS v4 · react-oidc-context (Keycloak) · React Router v7 · `@microsoft/signalr`

## Developer Commands

```bash
npm run dev        # start dev server (http://localhost:5173)
npm run build      # tsc -b && vite build
npm run lint       # eslint
npm run preview    # preview production build
```

Required env vars (create `.env.local` — copy from `.env.local.example`):
```
VITE_OIDC_AUTHORITY=http://localhost:8080/realms/rpsls
VITE_OIDC_CLIENT_ID=rpsls-ui
VITE_OIDC_REDIRECT_URI=http://localhost:5173/
VITE_OIDC_POST_LOGOUT_REDIRECT_URI=http://localhost:5173/
VITE_OIDC_SCOPE=openid profile email roles
VITE_API_BASE_URL=http://localhost:5144
```

**Environment strategy — build-time only.** `src/env.ts` reads `import.meta.env` directly; Vite bakes these values into the JS bundle at compile time. There is no `window.__env__` object and no runtime `env.js` script. For Docker, the `ui` service in `docker-compose.yml` passes the same vars via `build.args` → `ARG` declarations in the `Dockerfile`. See [UI_PLAN.md §0](../docs/UI_PLAN.md) and [ADR-0011](../docs/adr/ADR-0011-build-time-env-config.md).

## Auth

- OIDC via **react-oidc-context** + **oidc-client-ts**. Config: `src/auth/oidcConfig.ts` (reads all OIDC env vars, sets `automaticSilentRenew`, persists tokens in `localStorage`).
- **Always use `useCurrentUser()`** (`src/hooks/useCurrentUser.ts`) — it decodes both `realm_access.roles` and `resource_access` from the JWT. Never call `useAuth()` directly in components.
- **Always use `useApi()`** (`src/hooks/useApi.ts`) — returns a memoized `ApiClient` bound to the current token. Never instantiate `ApiClient` directly.
- Protected routes are wrapped with `<RequireAuth>` (`src/components/RequireAuth.tsx`). The root `/` is handled by `<RootRedirect>`.
- **Token provider ownership**: `MeProvider` (`src/contexts/MeContext.tsx`) calls `setAccessTokenProvider` and `setTokenExpiredCallback` as its first `useEffect`. It is the highest tree node that makes API calls, so it initialises these singletons before any `apiFetch` request fires. `useApi` does **not** set them — it only returns the `ApiClient` instance. Do not add token-provider setup elsewhere.

## API Client

`ApiClient` (`src/api/client.ts`) — generic, transport-only. Throws `ApiError` on non-2xx. `GET`, `POST`, `PUT`, `DELETE`, `PATCH` methods are available. Pass `anonymous: true` in options to skip auth header.

> ⚠️ `src/api/pve.ts` is a **temporary mock** (local `Math.random`). Replace with a real `POST /v2/...` call when wiring the v2 PVE endpoint.

## Game Logic

`src/game/moves.ts` defines `MoveId` (string union: `'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'`), `MOVES` array, and `resolveRound()`. **PascalCase matches the v2 API wire format exactly** — no mapping layer needed.

## Routing

Defined in `src/routing/Routes.tsx`. Protected routes use `<RequireAuth>`. Planned v2 routes (from `docs/UI_PLAN.md`):

| Route | Page |
|---|---|
| `/play/pve` | PVE game (v2) |
| `/play/pvp/new` | PVP lobby creation |
| `/play/multiplayer/new` | Multiplayer lobby |
| `/play/join/:joinToken` | Join via link |
| `/play/room/:gameGuid` | Lobby + active game (single route) |
| `/leaderboards` | Leaderboard (mode tabs) |
| `/profile` | Player profile |
| `/admin` | Admin (rpsls-admin role required) |

## Non-Negotiable Conventions

- **TypeScript strict** — no `any` except clearly-marked SignalR payload interop boundaries.
- **No code comments** — names carry meaning; JSDoc-free TypeScript types document intent.
- **GUIDs only on the wire** — never store, display, or transmit internal `int` IDs.
- **No shadcn / HeadlessUI** — Tailwind v4 custom components only. Note: Tailwind v4 API differs from v3 (no `tailwind.config.js`; use CSS `@theme` directives).
- **State management** — React Context + hooks only. No Redux, Zustand, or TanStack Query.
- **i18n** — all user-facing strings go through `react-i18next` `t()` (English-only for now, but scaffold must be respected).
- **Mobile-first** — layouts must work at 360px through desktop.
- **SignalR** — use `@microsoft/signalr`. Call `GET /v2/games/{guid}/state` to rehydrate on reconnect; use `withAutomaticReconnect()`.
