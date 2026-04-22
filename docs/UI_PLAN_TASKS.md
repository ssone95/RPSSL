# Tasks: RPSLS UI Implementation

> **Navigation**: [Index](INDEX.md) · [UI Plan](UI_PLAN.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md)

## Instructions

This document is the **execution checklist** for the frontend work specified in [UI_PLAN.md](./UI_PLAN.md). The plan is the authoritative source of truth for *what*, *why*, and *how it must behave*; this document is the authoritative source for *which discrete units of work remain* and *which have already shipped*. Read both before touching a file — every task below maps 1:1 to one or more lines in the plan, and every task references the plan section that owns its rationale.

### How to use this file

1. **Pick a task that is `[ ]` and whose dependencies are `[x]`.** Tasks are grouped by the **Phase plan** in [UI_PLAN §12](./UI_PLAN.md) (C → B → N → P → G → R → V). Within a phase, ordering is roughly dependency-first; explicit dependencies are called out inline.
2. **Read the corresponding section of `UI_PLAN.md`** before writing code. Do not infer behavior from the task label alone — the plan carries the contract, the component shapes, the event payloads, and the cross-references you need.
3. **Mark the task `[x]` only when it is fully done**: code compiles (`npm run build`), lint passes (`npm run lint`), file is at the documented path, the public surface matches the plan, and all referenced behaviors work locally.
4. **Do not reorder, rename, or merge tasks** without updating the plan first. If a task turns out to be wrong, fix the plan, then update the task here in the same commit.
5. **Do not skip verification tasks.** The §14 walk-throughs are the contract that says "the UI actually behaves as designed".
6. **When every task is `[x]`, post a summary in chat** covering: (a) what was delivered, (b) any deviation from the plan with rationale, (c) any verification step waived and why, (d) follow-up items spawned by this work.

### Hard constraints (apply to every task — non-negotiable, see [UI_PLAN §1](./UI_PLAN.md))

- **TypeScript strict.** No `any` except at clearly-marked `// signalr-interop` boundaries. Never use `as unknown as T` to silence errors.
- **No comments in code.** No `//`, no `/* */`, no JSDoc. Names carry meaning. The plan documents intent in markdown; the code does not duplicate it.
- **GUIDs only on the wire.** Never store, display, or transmit internal `int` IDs.
- **All v2 API calls go through `src/api/v2/`** resource modules. Components never `fetch()` directly and never import from `src/api/client.ts` (that file stays for internal use by `apiFetch` only).
- **Always use `useCurrentUser()`** — never call `useAuth()` directly in components or pages.
- **Always use `useApi()`** — never instantiate `ApiClient` directly in components or pages.
- **All hub interaction goes through `src/signalr/gameClient.ts`** — components never import `@microsoft/signalr` directly.
- **All user-facing strings via `t()`.** No string literals in JSX content (attribute strings like `className` are exempt).
- **State management: React Context + hooks only.** No Redux, Zustand, or TanStack Query.
- **Tailwind v4 custom components only.** No shadcn, no HeadlessUI. No `tailwind.config.js` — use CSS `@theme` directives.
- **Mobile-first layout.** Every new component must be usable at 360px wide.
- **No new `npm` dependencies** beyond `@microsoft/signalr`, `react-i18next`, `i18next`, and `qrcode.react` (plan §13). Any additional package requires updating the plan first.
- **`npm run build` and `npm run lint` must pass** after every task before marking it `[x]`.

### Conventions used in this checklist

- A task that touches an existing file is preferred over creating a new one.
- A task labeled "**(verify)**" is a manual check, not a code change.
- A `[x]` here means the work is verified shipped on `main` against the current plan. If you discover otherwise, downgrade it to `[ ]` and add a note.
- Each task lists the plan section it implements in parentheses, e.g. *(plan §2)*.

---

## Phase I — Infrastructure (local dev + Docker build)

Developer-experience and build pipeline setup. Independent of all feature phases; should be done before `npm run dev` is used by any developer.

- [x] **I.1** Simplify `src/env.ts` — remove `window.__env__` and the `get()` helper; read `import.meta.env` directly. Vite replaces these at compile time for both `npm run dev` and `npm run build` *(plan §0 Environment config)*.
- [x] **I.2** Remove `<script src="/env.js">` from `index.html`. No runtime script injection needed now that env is baked at build time *(plan §0 Environment config)*.
- [x] **I.3** Add `ARG VITE_*` declarations to `Dockerfile` (before the `COPY . .` + `npm run build` step) so that Docker build-time values are available to Vite. Replace `ENTRYPOINT ["/docker-entrypoint.sh"]` with `CMD ["nginx", "-g", "daemon off;"]` — the entrypoint script's only job was generating `env.js` at container start, which is no longer needed *(plan §0 Environment config)*.
- [x] **I.4** Move UI env vars from `environment:` to `build.args:` on the `ui` service in `docker-compose.yml`. Values are now baked into the JS bundle at `docker compose build` time rather than injected at container start *(plan §0 Environment config)*.
- [x] **I.5** Create `rpssl-ui/.env.local` (gitignored by `*.local`) with local dev values pointing at `http://localhost:5173` (Vite dev server) and `http://localhost:5144` (API). Create `rpssl-ui/.env.local.example` (committed) as a template for new developers *(plan §0 Environment config)*.

---

## Phase C — Cleanup

Remove all v1-only code. No new files. Dependencies: none.

- [x] **C.1** Delete `src/pages/PvePage.tsx` *(plan §2)*.
- [x] **C.2** Delete `src/api/pve.ts` *(plan §2)*.
- [x] **C.3** Remove the `/play/pve` route from `src/routing/Routes.tsx` and any import of `PvePage` *(plan §2)*.
- [x] **C.4** Remove the `/play` route (current `HomePage` placeholder) from `src/routing/Routes.tsx`; keep the catch-all `Navigate to="/"` *(plan §5.1)*.
- [x] **C.5** Remove the **Play** nav item pointing to `/play` from `src/components/Navbar.tsx` *(plan §2)*.
- [x] **C.6** Remove the **Who Am I** nav item from `src/components/Navbar.tsx` (route and page stay for diagnostics, nav link is removed per §5.7) *(plan §5.7)*.
- [x] **C.7** Update `src/game/moves.ts` — rename `MoveId` values from lowercase (`'rock' | 'paper' | 'scissors' | 'lizard' | 'spock'`) to PascalCase (`'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'`). Update `MOVES` array entries, `BEATS` map keys and values, and `resolveRound` / `randomMove` call sites in the same file. No separate mapping layer *(plan §2)*.
- [x] **C.8 (verify)** `npm run build` and `npm run lint` pass with zero errors after cleanup.

---

## Phase B — Base

Shared infrastructure consumed by every subsequent phase. Depends on: Phase C complete.

### B.1 Install dependencies

- [x] **B.1.1** Install `@microsoft/signalr` (latest 8.x) — `npm install @microsoft/signalr` *(plan §13)*.
- [x] **B.1.2** Install `react-i18next` and `i18next` — `npm install react-i18next i18next` *(plan §13)*.
- [x] **B.1.3** Install `qrcode.react` — `npm install qrcode.react` *(plan §13)*.

### B.2 API v2 types

- [x] **B.2.1** Create `src/api/v2/types.ts` with all DTO and enum type aliases verbatim from the plan: `MeDto`, `UserDto`, `PlayerDto`, `GameDto`, `LobbyDto`, `GameStateDto`, `RoundStateDto`, `LeaderboardEntryDto`, `BanRequest`, `SuspendRequest`, `ResetLeaderboardRequest`, `CreateMultiplayerRequest`, `SubmitMoveRequest`, `ParticipantView`, `RoundResultView`. Enums: `GameMode`, `Move`, `MatchResult`, `AbortReason`, `GameStatus`, `RoundState` *(plan §3.1)*.

### B.3 API v2 http helper

- [x] **B.3.1** Create `src/api/v2/http.ts` exporting `setAccessTokenProvider(fn: () => string | undefined)` and `apiFetch<TResponse>(path: string, init?: RequestInit): Promise<TResponse>`. The helper prepends `import.meta.env.VITE_API_BASE_URL`, attaches `Authorization: Bearer <token>` and `Content-Type: application/json` *(plan §3.1)*.
- [x] **B.3.2** In `apiFetch`, map non-2xx responses: `401` calls the `tokenExpired` event callback; `403` throws `ForbiddenError(code, message)`; `409` throws `ConflictError(code, message)`; all others throw `ApiError(status, code?, message)`. Define the three error classes in the same file *(plan §3.1)*.

### B.4 API v2 resource modules

- [x] **B.4.1** Create `src/api/v2/users.ts` with `getMe()`, `deactivateMe()`, `reactivateMe()` *(plan §3.2)*.
- [x] **B.4.2** Create `src/api/v2/players.ts` with profile bootstrap/update functions matching the backend split: `ensureProfile()` (`POST /v2/Players/me/profile`, no body), `updateDisplayName(displayName)` (`PATCH /v2/Players/me/profile`), `deactivateMyProfile()`, `reactivateMyProfile()` *(plan §3.2)*.
- [x] **B.4.3** Create `src/api/v2/games.ts` with `startPve()`, `startPvp()`, `startMultiplayer(expectedPlayers: number)`, `joinByToken(joinToken: string)`, `leave(gameGuid: string)`, `submitMove(gameGuid: string, roundNumber: number, move: Move)`, `getState(gameGuid: string)` *(plan §3.2)*.
- [x] **B.4.4** Create `src/api/v2/leaderboard.ts` with `getTop(mode: GameMode, top?: number)` (default `top=10`) and `reset(mode: GameMode, reason?: string)` *(plan §3.2)*.
- [x] **B.4.5** Create `src/api/v2/admin.ts` with `banUser(userGuid: string, reason: string)`, `unbanUser(userGuid: string)`, `suspendPlayer(playerGuid: string, until: string, reason: string)`, `unsuspendPlayer(playerGuid: string)` *(plan §3.2)*.

### B.5 Wire access token provider

- [x] **B.5.1** ~~Update `src/hooks/useApi.ts`~~ — **SUPERSEDED by B.5.3**. Token provider setup is no longer in `useApi`.
- [x] **B.5.2** ~~In `src/hooks/useApi.ts`, call `setTokenExpiredCallback`~~ — **SUPERSEDED by B.5.3**.
- [x] **B.5.3** Move `setAccessTokenProvider(() => auth.user?.access_token)` and `setTokenExpiredCallback(() => navigate('/login', { replace: true }))` into `MeProvider` (`src/contexts/MeContext.tsx`) as the **first** `useEffect` (before the `fetchMe` effect). React runs effects in declaration order within a component, so the token is set before any API call fires. Remove both calls from `src/hooks/useApi.ts`; `useApi` now only returns a memoised `ApiClient`. **Root cause fixed**: `MeContext` makes API calls (`getMe`, `ensureProfile`) before any child component calling `useApi` has mounted — placing setup in `useApi` meant the token was never present for those first calls, resulting in universal `401` errors after login *(plan §3.1, §7)*.

### B.6 i18n scaffold

- [x] **B.6.1** Create `src/i18n/locales/en.json` with namespaces `common`, `game`, `lobby`, `leaderboard`, `admin`, `errors` — initially populated with all user-visible strings extracted from existing pages and components *(plan §11)*.
- [x] **B.6.2** Create `src/i18n/index.ts` initialising `react-i18next` with `initReactI18next`, pointing at `en.json`, `lng: 'en'`, `fallbackLng: 'en'`, `interpolation: { escapeValue: false }` *(plan §11)*.
- [x] **B.6.3** Import `src/i18n/index.ts` in `src/main.tsx` (side-effect import, before `App` is rendered) *(plan §11)*.
- [x] **B.6.4** Update existing components (`Navbar`, `PlayerBadge`, `LoadingScreen`, `RequireAuth`) to wrap their user-visible strings with `t()` from `useTranslation()` *(plan §11)*.

### B.7 MeContext + useMe hook

- [x] **B.7.1** Create `src/contexts/MeContext.tsx` exporting `MeProvider` and `useMeContext`. Context value shape: `{ me: MeDto | null; meReady: boolean; refresh: () => Promise<void>; hasRole: (role: 'rpsls-user' | 'rpsls-admin') => boolean }` *(plan §7)*.
- [x] **B.7.2** Implement `MeProvider` — on mount (when `isAuthenticated`), call `getMe()`; if `me.player == null`, immediately call the no-body profile bootstrap (`POST /v2/Players/me/profile`) then re-fetch `getMe()`. Store result in context state. `refresh()` re-runs `getMe()` and updates context *(plan §7)*.
- [x] **B.7.3** Implement `hasRole` inside `MeProvider` by reading `realm_access.roles` from the OIDC access token via `useCurrentUser()` *(plan §7)*.
- [x] **B.7.4** Wrap `<App>` with `<MeProvider>` in `src/main.tsx` (inside the OIDC `AuthProvider`) *(plan §7)*.
- [x] **B.7.5** Add `meReady: boolean` state to `MeProvider` (initial `false`). Set to `true` in the `finally` block of `fetchMe` (fires whether `getMe`/`ensureProfile` succeeds or throws). Reset to `false` in the `auth.isAuthenticated === false` branch so a subsequent login starts from `false` again *(plan §7)*.
- [x] **B.7.6** Gate `<RequireAuth>` on `meReady`: after the OIDC `isLoading` check and the `isAuthenticated` redirect, add `if (!meReady) return <LoadingScreen />`. This blocks every protected page from rendering until the `/me` call (and silent `ensureProfile` if needed) has settled, guaranteeing user account initialisation is complete before any page can interact with the API *(plan §7)*.

### B.8 RequireAdmin guard

- [x] **B.8.1** Create `src/components/RequireAdmin.tsx` — composes `<RequireAuth>` and checks `hasRole('rpsls-admin')` from `useMeContext()`; renders children if the role is present, otherwise redirects to `/` with a toast *(plan §7, §5.1)*.

### B.8.2 Logout fix — Keycloak 26 compatibility

- [x] **B.8.2** Replace `auth.signoutRedirect()` in `useCurrentUser.logout()` with a two-step manual logout: (1) `auth.removeUser()` to clear local OIDC state; (2) browser redirect to the Keycloak end-session endpoint using only `client_id` + `post_logout_redirect_uri` (no `id_token_hint`). Keycloak 26 (`latest`) rejects `id_token_hint` when the server-side session has expired, causing an "Invalid parameter" error screen. See [ADR-0013](../docs/adr/ADR-0013-keycloak26-logout-without-id-token-hint.md) *(plan §7)*.

### B.9 Error boundary + account-unavailable view

- [x] **B.9.1** Create `src/components/ErrorBoundary.tsx` — a React class error boundary that catches unhandled `ForbiddenError` with codes `user_banned`, `user_inactive`, `player_inactive`, `player_suspended` and renders a full-screen "Account unavailable" view with the error message and a **Log out** button *(plan §10)*.
- [x] **B.9.2** Wrap `<AppRoutes>` with `<ErrorBoundary>` in `src/App.tsx` *(plan §10)*.

### B.10 Toast provider

- [x] **B.10.1** Create `src/contexts/ToastContext.tsx` exporting `ToastProvider` and `useToast`. `useToast()` returns `{ showToast(message: string, variant: 'success' | 'error' | 'info'): void }`. Toasts auto-dismiss after 4 seconds. Renders using `role="status"` (info/success) or `role="alert"` (error) *(plan §10, §11)*.
- [x] **B.10.2** Create `src/components/ToastContainer.tsx` — the visual layer, positioned fixed bottom-right, Tailwind-only styling, mobile-safe *(plan §10)*.
- [x] **B.10.3** Mount `<ToastProvider>` + `<ToastContainer>` in `src/App.tsx` *(plan §10)*.

### B.11 ActiveGameBanner

- [x] **B.11.1** Create `src/components/ActiveGameBanner.tsx` — reads `me.activeGame` from `useMeContext()`. When present and current path is not `/play/room/:gameGuid`, renders a sticky top banner: translated "You have a game in progress" text + **Resume** link navigating to `/play/room/:gameGuid`. No dismiss button *(plan §5.6)*.
- [x] **B.11.2** Mount `<ActiveGameBanner>` inside `src/App.tsx` below `<Navbar>` and above `<main>` *(plan §5.6)*.

- [x] **B.12 (verify)** `npm run build` and `npm run lint` pass. `MeContext`, `i18n`, and `ToastProvider` are wired; `RequireAdmin` exists. No runtime errors on `npm run dev`.

---

## Phase N — Navigation

Routes + Navbar updates + empty page stubs. Depends on: Phase B complete.

### N.1 Routing

- [x] **N.1.1** Add `/leaderboards` route inside `<RequireAuth>` in `src/routing/Routes.tsx`. The backend enforces auth on `GET /v2/Leaderboard/{mode}/{top?}` — unauthenticated visitors are redirected to `/login` *(plan §5.1, §6.3)*.
- [x] **N.1.2** Add `/play/pve` route inside `<RequireAuth>` (stub component `PvePage`) *(plan §5.1)*.
- [x] **N.1.3** Add `/play/pvp/new` route inside `<RequireAuth>` (stub `CreatePvpPage`) *(plan §5.1)*.
- [x] **N.1.4** Add `/play/multiplayer/new` route inside `<RequireAuth>` (stub `CreateMultiplayerPage`) *(plan §5.1)*.
- [x] **N.1.5** Add `/play/join/:joinToken` route inside `<RequireAuth>` (stub `JoinPage`) *(plan §5.1)*.
- [x] **N.1.6** Add `/play/room/:gameGuid` route inside `<RequireAuth>` (stub `GameRoomPage`) *(plan §5.1)*.
- [x] **N.1.7** Add `/profile` route inside `<RequireAuth>` (stub `ProfilePage`) *(plan §5.1)*.
- [x] **N.1.8** Add `/admin` route inside `<RequireAdmin>` (stub `AdminPage`) *(plan §5.1)*.

### N.2 Navbar

- [x] **N.2.1** Replace the current `navItems` array in `src/components/Navbar.tsx` with a **Play** dropdown button (PVE / PVP / Multiplayer links), **Leaderboards** link, **Profile** link, and **Admin** link (rendered only when `hasRole('rpsls-admin')` is true) *(plan §5.7)*.
- [x] **N.2.2** Implement the **Play** dropdown as a keyboard-accessible `<details>`/`<summary>` or `button` + absolutely-positioned panel using only Tailwind classes. Closes on outside click and on `Escape` *(plan §5.7)*.
- [x] **N.2.3** Add `<LogoutButton>` (existing component) into the Navbar's right-hand action area alongside the existing `<ThemeToggle>` *(plan §5.7)*.

### N.3 Page stubs

- [x] **N.3.1** Create stub `src/pages/PvePage.tsx` — renders a translated heading and a spinner placeholder *(plan §5.3)*.
- [x] **N.3.2** Create stub `src/pages/CreatePvpPage.tsx` — heading placeholder *(plan §5.3)*.
- [x] **N.3.3** Create stub `src/pages/CreateMultiplayerPage.tsx` — heading placeholder *(plan §5.3)*.
- [x] **N.3.4** Create stub `src/pages/JoinPage.tsx` — heading placeholder *(plan §5.1)*.
- [x] **N.3.5** Create stub `src/pages/GameRoomPage.tsx` — heading placeholder *(plan §5.2)*.
- [x] **N.3.6** Create stub `src/pages/ProfilePage.tsx` — heading placeholder *(plan §6.1)*.
- [x] **N.3.7** Create stub `src/pages/AdminPage.tsx` — heading placeholder *(plan §6.2)*.

- [x] **N.4 (verify)** `npm run build` passes. All new routes render their stub without runtime errors. Navbar Play dropdown opens and closes correctly. Admin link is hidden for non-admin users.

---

## Phase P — Pages (REST only)

Full implementations of pages that use only REST calls. Depends on: Phases B and N complete.

### P.0 Shared page components

Build these before any page that consumes them. All strings via `t()`, Tailwind-only, mobile-first. Depends on: Phase N complete.

- [x] **P.0.1** Create `src/components/shared/TabBar.tsx` — generic tab strip. Props: `tabs: { key: string; label: string }[]`, `activeKey: string`, `onChange: (key: string) => void`. Uses `role="tablist"` / `role="tab"` / `aria-selected`; arrow-key navigation. Strings passed in from the parent — no literals inside the component *(plan §5.0, §6.3, §11)*.
- [x] **P.0.2** Create `src/components/shared/LoadingSkeleton.tsx` — N pulsing placeholder rows using Tailwind `animate-pulse`. Props: `rows?: number` (default 3), optional `className` *(plan §5.0, §6.3)*.
- [x] **P.0.3** Create `src/components/shared/EmptyState.tsx` — full-width centered message with optional CTA button. Props: `message: string`, `action?: { label: string; onClick: () => void }` *(plan §5.0, §6.3)*.
- [x] **P.0.4** Create `src/components/ConfirmModal.tsx` — native `<dialog>` element with `showModal()` / `close()`. Props: `title: string`, `message: string`, `confirmLabel: string`, `onConfirm: () => void`, `onCancel: () => void`. Focus trapped inside; `Escape` and backdrop click both call `onCancel` *(plan §5.0, §6.1, §6.2)*.

### P.1 LeaderboardsPage rewrite

- [x] **P.1.1** Implement `src/pages/LeaderboardsPage.tsx` — three tabs: Pve / Pvp / PvpMultiplayer. Active tab stored in `?mode=` query param; default `Pve`. Each tab calls `getTop(mode, 10)` from `src/api/v2/leaderboard.ts` *(plan §6.3)*.
- [x] **P.1.2** Render a loading skeleton (three placeholder rows) while fetching and an empty state ("No scores yet — go play a game." via `t()`) when the array is empty *(plan §6.3)*.
- [x] **P.1.3** Render the table: Rank, Display name (fall back to `username` when `displayName` is null), Wins, Losses, Draws, Points, Games played. All column headers via `t()` *(plan §6.3)*.
- [x] **P.1.4** Delete `src/api/leaderboard.ts` (mock replaced by `src/api/v2/leaderboard.ts`). Remove any imports of the old file *(plan §2)*.
- [x] **P.1.5** Add `ScoreboardParticipantDto` and `ScoreboardMatchDto` to `src/api/v2/types.ts` mirroring the API reference scoreboard schema: participant GUID/display name/username/seat/final score/result plus match GUID/mode/completed time/winner-or-draw result/participants *(plan §6.4)*.
- [x] **P.1.6** Add `getScoreboard(mode)` to `src/api/v2/leaderboard.ts`, calling `GET /v2/Leaderboard/{mode}/scoreboard` and returning `ScoreboardMatchDto[]` *(plan §6.4)*.
- [x] **P.1.7** Add a `view=leaderboard|scoreboard` query param to `LeaderboardsPage`; keep `?mode=` as the mode selector and default to `view=leaderboard&mode=Pve` *(plan §6.4)*.
- [x] **P.1.8** Render Scoreboard as a second tab/section on `/leaderboards`. It shows the latest 10 completed matches for the selected mode with mode, completed time, participants, winner/draw result, and final scores. Use responsive cards or a table without adding UI libraries *(plan §6.4)*.
- [x] **P.1.9** Add scoreboard loading, error, and empty states. The empty-state copy must mention "since the last reset" because admin reset hides prior matches for the selected mode *(plan §6.4)*.
- [x] **P.1.10** Update `src/i18n/locales/en.json` with all Scoreboard labels, result labels, empty text, and admin reset copy *(plan §6.4)*.

### P.2 ProfilePage

- [x] **P.2.1** Implement `src/pages/ProfilePage.tsx` — renders current `MeDto` from `useMeContext()`. Shows username, email, display name (editable inline via a text input + Save button) *(plan §6.1)*.
- [x] **P.2.2** Save display name by calling `updateDisplayName(displayName)` from `src/api/v2/players.ts`; on success call `refresh()` from `useMeContext()` and show a success toast *(plan §6.1)*.
- [x] **P.2.3** Add **Deactivate player profile** and **Deactivate user account** action buttons, each gated by `<ConfirmModal>` (P.0.4). Reactivate counterparts rendered when the respective flag is inactive *(plan §6.1)*.

### P.3 AdminPage

- [x] **P.3.1** Implement `src/pages/AdminPage.tsx` with three form sections on one page: Ban user, Suspend player, Reset leaderboard *(plan §6.2)*.
- [x] **P.3.2** Ban user form: `userGuid` text input + `reason` text input → `banUser(...)`. Below it, Unban user form: `userGuid` → `unbanUser(...)`. Both show success toast and clear on success; show inline error message on failure *(plan §6.2)*.
- [x] **P.3.3** Suspend player form: `playerGuid` text input + `until` `datetime-local` input + `reason` text input → `suspendPlayer(...)`. Below it, Unsuspend form → `unsuspendPlayer(...)`. Same success/error UX *(plan §6.2)*.
- [x] **P.3.4** Reset leaderboard section: `mode` `<select>` (Pve / Pvp / PvpMultiplayer) + optional `reason` text input → opens `<ConfirmModal>` (P.0.4) → on confirm calls `reset(mode, reason)` from `src/api/v2/leaderboard.ts`. Shows success toast on completion *(plan §6.2)*.
- [x] **P.3.5** Update Admin reset labels, confirmation message, and success toast to say the selected mode's leaderboard and scoreboard are reset together; no new reset endpoint or UI form is added *(plan §6.2, §6.4)*.

- [x] **P.4 (verify)** Leaderboard tabs load real data from the API. Profile page displays and saves. Admin forms submit and show toast confirmations. `npm run build` passes.

---

## Phase G — Game creation flows

REST-only flows that create or join a game and land on the room route. Depends on: Phases B and N complete.

### G.0 Shared game-creation pieces

Build these before the three creation pages that share them.

- [x] **G.0.1** Create `src/components/game/ActiveGameConflict.tsx` — shared conflict panel rendered when `ConflictError('active_game_exists')` is caught. Props: `activeGameGuid: string`. Renders a translated heading and a **Resume** button navigating to `/play/room/:activeGameGuid` *(plan §5.3)*.
- [x] **G.0.2** Create `src/hooks/useCreateGame.ts` — shared hook capturing the create → conflict → navigate pattern. Accepts `create: () => Promise<{ gameGuid: string }>`. Returns `{ trigger: () => Promise<void>; status: 'idle' | 'creating' | 'conflict'; activeGameGuid?: string }`. On `ConflictError('active_game_exists')` sets `status='conflict'` and stores `ConflictError.activeGame.gameGuid`, falling back to `useMeContext().me.activeGame` *(plan §5.3)*.

- [x] **G.1** Implement `src/pages/PvePage.tsx` — calls `useCreateGame(() => startPve())`. Renders `<ActiveGameConflict>` (G.0.1) when `status === 'conflict'`; navigates to `/play/room/:gameGuid` on success *(plan §5.3)*.
- [x] **G.2** Implement `src/pages/CreatePvpPage.tsx` — button triggers `useCreateGame(() => startPvp())`. Same conflict / success behaviour via G.0 pieces *(plan §5.3)*.
- [x] **G.3** Implement `src/pages/CreateMultiplayerPage.tsx` — number input (3–9 players) + **Create** button; triggers `useCreateGame(() => startMultiplayer(expectedPlayers))`. Same conflict / success behaviour via G.0 pieces *(plan §5.3)*.
- [x] **G.4** Implement `src/pages/JoinPage.tsx` — reads `:joinToken` from the frontend `/play/join/:joinToken` route, calls `POST /v2/Games/join/{joinToken}` through `joinByToken(joinToken)` on mount, and navigates to `/play/room/:gameGuid` on success. Preserve `active_game_exists.activeGame` for the Resume conflict panel; otherwise render a translated error message with a **Go home** link *(plan §5.1)*.

- [x] **G.5 (verify)** Clicking PVE creates a game and navigates to `/play/room/:guid`. Clicking PVP and Multiplayer do the same. Join link from lobby share navigates to the room. Conflict error shows Resume panel.

---

## Phase R — Realtime

SignalR client, reducer, and all game room views. Depends on: Phase G complete **and** backend phases R/S/H shipped.

### R.1 Dependencies installation

- [x] **R.1.1** Install `qrcode.react` if not already installed in B.1 *(plan §13)*.

### R.0 Shared game components

Build these before the views and hooks that compose them. None require packages beyond React + Tailwind. Depends on: R.1 complete, B.2 types available.

- [x] **R.0.1** Create `src/components/game/ConnectionDot.tsx` — small colored status circle. Props: `connected: boolean`, `label?: string` (visually hidden via `sr-only` for screen readers). Green when connected, slate when disconnected. Used by `LobbyView`, `ActiveView`, and `Scoreboard` *(plan §5.0, §5.2)*.
- [x] **R.0.2** Create `src/components/game/OutcomeBadge.tsx` — pill badge with variant-dependent Tailwind color class and translated label for `'Win' | 'Loss' | 'Draw'`. Props: `outcome: MatchResult`. Used by `CompletedView` and `RoundHistoryStrip` *(plan §5.0, §5.2)*.
- [x] **R.0.3** Create `src/components/game/Scoreboard.tsx` — participant score table. Props: `participants: ParticipantView[]`, `scores: Record<string, number>`, `myPlayerGuid: string`, `showConnectionDot?: boolean`. Each row: display name (bold for the current player), cumulative score, optional `<ConnectionDot>` (R.0.1). Used by `ActiveView` and `CompletedView` *(plan §5.0, §5.2)*.
- [x] **R.0.4** Create `src/components/game/MoveButton.tsx` — single move button atom. Props: `move: Move`, `onSelect: (move: Move) => void`, `disabled: boolean`, `selected: boolean`. Renders move emoji + translated label; `aria-label` from `t('game.submitMove', { move })`; `aria-pressed={selected}`. Used by `MovePicker` *(plan §5.0, §5.4, §11)*.
- [x] **R.0.5** Create `src/components/game/RoundHistoryStrip.tsx` — scrollable resolved-rounds list. Each row: round number, each participant's move emoji (revealed after resolution), `<OutcomeBadge>` (R.0.2) for the current player. Props: `history: RoundResultView[]`, `myPlayerGuid: string`. Used by `ActiveView` *(plan §5.0, §5.2)*.
- [x] **R.0.6** Create `src/components/game/ParticipantList.tsx` — ordered lobby participant list. Props: `participants: ParticipantView[]`, `expectedPlayers: number`. Renders filled seats (seat number + display name + `<ConnectionDot>`) and empty seat placeholders for unfilled seats. Used by `LobbyView` *(plan §5.0, §5.2)*.

### R.2 SignalR game client

- [x] **R.2.1** Create `src/signalr/gameClient.ts` — owns a single lazily-built `HubConnection` targeting `${VITE_API_BASE_URL}/hubs/game` with `accessTokenFactory` reading from the same OIDC source as `apiFetch`. Configures `withAutomaticReconnect([0, 1000, 2000, 5000, 10000])` *(plan §4.1)*.
- [x] **R.2.2** Export from `gameClient.ts`: `connect()`, `disconnect()`, `joinGame(gameGuid): Promise<GameStateDto>`, `leaveGame(gameGuid): Promise<void>`, `on(event, handler): UnsubscribeFn`. Internal event names match backend camelCase hub method names exactly *(plan §4.1)*.
- [x] **R.2.3** Define `HubEvent` discriminated union in `src/signalr/events.ts` with one member per server→client event: `LobbyState`, `GameStarted`, `RoundStarted`, `RoundResolved`, `MoveAcknowledged`, `ParticipantConnectionChanged`, `GameCompleted`, `GameAborted`. Payload types mirror the backend `HubDtos` *(plan §4.1)*.
- [x] **R.2.4** Register `onreconnected` on the hub connection in `gameClient.ts` — the reconnected callback receives `connectionId` and must be forwarded to the consumer (via an `onReconnected` event slot) so `useGameRoom` can trigger state rehydration *(plan §4.2)*.
- [x] **R.2.5** Register `onclose` on the hub connection — fires after auto-reconnect gives up. Expose via an `onFailed` event slot *(plan §4.1)*.

### R.3 Room reducer

- [x] **R.3.1** Create `src/game/roomReducer.ts` defining `RoomState` type (verbatim from plan §5.2) and `RoomAction` discriminated union with actions: `REHYDRATE`, `GAME_STARTED`, `ROUND_STARTED`, `ROUND_RESOLVED`, `MOVE_ACKNOWLEDGED`, `PARTICIPANT_CONN_CHANGED`, `GAME_COMPLETED`, `GAME_ABORTED`, `CONNECTION_STATUS_CHANGED`, `MOVE_SUBMITTED_OPTIMISTIC`, `MOVE_SUBMIT_FAILED` *(plan §5.2)*.
- [x] **R.3.2** Implement `roomReducer(state: RoomState, action: RoomAction): RoomState`. Rules: `REHYDRATE` fully replaces state from `GameStateDto`; `ROUND_RESOLVED` deduplicates by `(roundNumber, resolvedAtUtc)` before pushing to `history`; stale events where `roundNumber < state.currentRound?.number` are ignored *(plan §5.2, §9)*.
- [x] **R.3.3** Implement `MOVE_SUBMITTED_OPTIMISTIC` — sets `currentRound.mySubmittedMove`; `MOVE_SUBMIT_FAILED` — clears it. `MOVE_ACKNOWLEDGED` is a no-op if `mySubmittedMove` is already set *(plan §5.4, §9)*.

### R.4 useGameRoom hook

- [x] **R.4.1** Create `src/hooks/useGameRoom.ts` — input `gameGuid: string`. On mount: `gameClient.connect()` then `gameClient.joinGame(guid)` to seed reducer. Subscribes to all seven hub events; each dispatches a typed `RoomAction` *(plan §4.2)*.
- [x] **R.4.2** In `useGameRoom`, on `onReconnected`: call `JoinGameGroup(gameGuid)` again through `gameClient.joinGame(gameGuid)` and dispatch `REHYDRATE` from the returned snapshot. Use `getState(gameGuid)` only as HTTP fallback when hub rejoin fails; the fallback does not resubscribe to group events *(plan §4.2)*.
- [x] **R.4.3** In `useGameRoom`, on `onFailed`: dispatch `CONNECTION_STATUS_CHANGED` with `'failed'` *(plan §4.1)*.
- [x] **R.4.4** Implement `submitMove(move: Move, roundNumber: number)` inside `useGameRoom` — dispatches `MOVE_SUBMITTED_OPTIMISTIC`, calls `submitMove(gameGuid, roundNumber, move)` from `src/api/v2/games.ts`. On `ConflictError` with `move_already_submitted`, no-op (server already has it). On other errors, dispatches `MOVE_SUBMIT_FAILED` and shows error toast *(plan §4.2, §5.4)*.
- [x] **R.4.5** Implement `leave()` inside `useGameRoom` — explicit leave and confirmed in-app navigation call `leave(gameGuid)` REST then `gameClient.leaveGame(gameGuid)`. Refresh/remount/unmount cleanup only unsubscribes and calls SignalR `LeaveGameGroup`; it must not call REST leave *(plan §4.2)*.
- [x] **R.4.6** Return `{ state, submitMove, leave, connectionStatus }` from `useGameRoom` *(plan §4.2)*.

### R.5 GameRoomPage and sub-views

- [x] **R.5.1** Implement `src/pages/GameRoomPage.tsx` — reads `:gameGuid` from URL params, calls `useGameRoom(gameGuid)`, derives `view` from `state.status`, and renders the appropriate sub-view. On `state.connection === 'failed'`, renders a top-of-page banner with translated "Connection lost" text and a **Retry** button that calls `gameClient.connect()` *(plan §5.2)*.
- [x] **R.5.2** Create `src/components/game/LobbyView.tsx` — composes `<ParticipantList>` (R.0.6), a `useCountdown(lobbyDeadlineUtc)` (R.8) display (days/hours/minutes/seconds), `<LobbyShare>` (R.7) shown only to the initiator, and a **Leave lobby** button. Includes an expected vs. joined count header *(plan §5.2)*.
- [x] **R.5.3** Create `src/components/game/ActiveView.tsx` — composes a round `N of M` heading, `<MovePicker>` (R.6) with the countdown ring from `useCountdown`, `<Scoreboard showConnectionDot>` (R.0.3), and `<RoundHistoryStrip>` (R.0.5) that grows on each `ROUND_RESOLVED` event *(plan §5.2)*.
- [x] **R.5.4** Create `src/components/game/CompletedView.tsx` — composes `<Scoreboard>` (R.0.3) in read-only mode, one `<OutcomeBadge>` (R.0.2) per participant showing their final result, and a **View leaderboard** link to `/leaderboards` *(plan §5.2)*.
- [x] **R.5.5** Create `src/components/game/AbortedView.tsx` — renders abort reason heading and a plain-language stats-impact message mapped from `state.abort.reason` (`LobbyTimeout` / `MassDisconnect` / `PlayerAbandoned` → "Loss recorded on your stats."; `HostLeft` / `Admin` → "No stats impact.") via `t()`. Renders a **Go home** link *(plan §5.2)*.

### R.6 MovePicker component

- [x] **R.6.1** Create `src/components/game/MovePicker.tsx` — renders five `<MoveButton>` atoms (R.0.4) in a responsive grid (2 cols at `sm`, 5 cols at `md`). Passes `move`, `selected`, `disabled` down to each atom and forwards `onSelect` to the parent's `submitMove` callback *(plan §5.4)*.
- [x] **R.6.2** Add a 6th **Random pick** button that calls `randomMove()` from `src/game/moves.ts` and forwards the result to `onSubmit`. The button disables immediately on first click, identical to manual move buttons *(plan §5.4)*.
- [x] **R.6.3** Add the circular SVG countdown ring driven by a single `requestAnimationFrame` loop (not `setInterval`) ticking against `deadlineUtc`. Include an `aria-live="polite"` hidden text label that updates every second with the remaining seconds *(plan §5.4, §11)*.
- [x] **R.6.4** Accept `disabled` prop — set to `true` when `mySubmittedMove` is set or `RoundResolved` has fired for the current round. Disabled state collapses the buttons row and shows the "Submitted: {MOVE} — waiting for {N} opponents" stub *(plan §5.4)*.

### R.7 LobbyShare component

- [x] **R.7.1** Create `src/components/game/LobbyShare.tsx` — two panels (side-by-side ≥ sm, stacked on mobile). Left panel: read-only URL input pre-filled with `buildLobbyShareUrl(joinToken)` (`/play/join/{joinToken}`) + **Copy link** button using `navigator.clipboard.writeText` with a success toast. Right panel: `<QRCodeSVG>` from `qrcode.react` rendering the same frontend share URL *(plan §5.5)*.

### R.8 Countdown timer

- [x] **R.8.1** Create `src/hooks/useCountdown.ts` — takes a `deadlineUtc: string` and returns `{ secondsLeft: number; expired: boolean }` updated via `requestAnimationFrame` *(plan §5.4)*.

- [x] **R.9 (verify)** Full game flow works end-to-end: PVE creates game, `GameRoomPage` loads, rounds play, game completes. PVP lobby join link works. Disconnect + reconnect rehydrates state correctly. Abort views show correct stats-impact messages. `npm run build` passes.

### R.fix SignalR event contract corrections (post-implementation fixes)

Bugs found during integration testing. Require backend S.9 tasks shipped before testable end-to-end. All changes are in `src/signalr/events.ts`, `src/game/roomReducer.ts`, and `src/hooks/useGameRoom.ts`. See [UI_PLAN §4.1–4.2](./UI_PLAN.md) for the corrected specification.

- [x] **R.fix.1** In `src/signalr/events.ts`: change `RoundStarted` payload field from `deadline` to `deadlineAt` to match backend wire format (`RoundStartedDto.DeadlineAt`) *(plan §4.1)*.
- [x] **R.fix.2** In `src/signalr/events.ts`: change `GameStarted` payload type from `GameStateDto` to the actual `GameStartedDto` shape: `{ gameGuid: string; mode: GameMode; participants: ParticipantView[]; totalRounds: number; firstRound: { roundNumber: number; deadlineAt: string } }` *(plan §4.1)*.
- [x] **R.fix.3** In `src/signalr/events.ts`: change `GameCompleted` payload type from `GameStateDto` to the actual `GameCompletedDto` shape: `{ outcomes: PlayerOutcomeView[]; isDraw: boolean }` *(plan §4.1)*.
- [x] **R.fix.4** In `src/signalr/events.ts`: update `RoundResolved` payload type to `{ roundNumber: number; isDraw: boolean; moves: PlayerMoveResultView[]; scores: RoundScoreView[]; resolvedAtUtc: string }` matching the corrected backend `RoundResolvedDto` shape *(plan §4.1, backend plan §6)*.
- [x] **R.fix.5** In `src/game/roomReducer.ts`: change `action.payload.deadline` to `action.payload.deadlineAt` in the `ROUND_STARTED` case *(plan §4.1)*.
- [x] **R.fix.6** In `src/game/roomReducer.ts`: replace the `GAME_STARTED` case — instead of calling `mapGameStateToRoomState(action.payload, state)`, implement `mapGameStartedToRoomUpdate(payload: GameStartedDto, state: RoomState): RoomState` that sets `status='Active'`, `currentRound` (from `payload.firstRound`), `totalRounds`, `participants` *(plan §5.2)*.
- [x] **R.fix.7** In `src/game/roomReducer.ts`: replace the `GAME_COMPLETED` case — instead of calling `mapGameStateToRoomState(action.payload, state)`, implement `mapGameCompletedToRoomUpdate(payload: GameCompletedDto, state: RoomState): RoomState` that sets `status='Completed'` and maps `payload.outcomes` to `finalOutcome` *(plan §5.2)*.
- [x] **R.fix.8** In `src/hooks/useGameRoom.ts`: in the `setup()` async function, distinguish `HubException` (hub method failure from `joinGame()`) from WebSocket-level failures. Hub method failures must show a "Could not join game" error state with a **Go home** link — **not** the generic "Connection lost" / "Retry connection" banner, since the WebSocket is still connected and `connect()` retry will not help *(plan §4.2)*.
- [x] **R.fix.9** In `src/hooks/useGameRoom.ts`: move all `gameClient.on(...)` / `gameClient.onReconnecting(...)` / `gameClient.onReconnected(...)` / `gameClient.onFailed(...)` subscriptions to **before** the `gameClient.joinGame(gameGuid)` call. Root cause: PVE rounds auto-resolve in ~200 ms via the external random API; all SignalR events (`GameStarted`, `RoundStarted`×N, `RoundResolved`×N, `GameCompleted`) fired during the `joinGame()` await and were silently dropped because `connection.on()` does not buffer missed events *(plan §4.2)*.
- [x] **R.fix.10** In `src/game/roomReducer.ts` (`mapGameStateToRoomState`): change `dto.currentRound.deadline` to `dto.currentRound.deadlineAt`. The backend `CurrentRoundDto` serialises the field as `deadlineAt`; the wrong access produced `undefined`, which caused `useCountdown` to skip its RAF loop — so the round timer on the first round never started until a subsequent `ROUND_STARTED` event overwrote the stale state *(plan §4.1)*.
- [x] **R.fix.11** In `src/api/v2/games.ts`: correct the return types for `startPvp` (was `{ game, lobby }` wrapper, is flat `LobbyDto`), `startMultiplayer` (same), and `joinByToken` (was same wrapper, is flat `GameDto | LobbyDto`). Update `CreatePvpPage.tsx`, `CreateMultiplayerPage.tsx`, and `JoinPage.tsx` to read `r.gameGuid` instead of `r.game.gameGuid`. The backend endpoints return the DTO directly, not wrapped *(plan §3.2)*.
- [x] **R.fix.12** In `RPSSL.Core/DTOs/Game/GameDtos.cs`: extend `GameStateDto` record with `ExpectedPlayers`, `JoinToken`, `JoinUrl`, and `LobbyDeadlineUtc` fields. Populate them in `GameFacadeService.GetStateAsync`. Without these, the PVP lobby view had no `joinToken` to derive the frontend share URL and `mapGameStateToRoomState` set `joinUrl`/`lobbyDeadlineUtc`/`expectedPlayers` to `undefined` for every `REHYDRATE` dispatch *(plan §4.1, backend plan §S.9)*.

---

## Phase V — Verification

Manual run-through of all flows from [UI_PLAN §14](./UI_PLAN.md). Depends on: all previous phases complete and backend fully operational.

- [ ] **V.1 (verify)** Authenticated PVE — log in, click Play → PVE, play five rounds, verify scoreboard and `/leaderboards` update *(plan §14.1)*.
- [ ] **V.2 (verify)** PVP auto-start — two browsers, two users; A creates PVP, copies join URL, B opens it; both transition lobby → active; play through *(plan §14.2)*.
- [ ] **V.3 (verify)** PVP lobby timeout — A creates PVP, waits; `AbortedView` shows `LobbyTimeout` reason with "Loss recorded" text; banner clears; leaderboard shows `losses += 1` *(plan §14.3)*.
- [ ] **V.4 (verify)** Multiplayer 5-player — host creates, four others join via QR; game auto-starts at fifth join *(plan §14.4)*.
- [ ] **V.5 (verify)** Mid-game disconnect + reconnect — refresh one player's tab mid-round; `ParticipantConnectionChanged` dots update on others; reconnected tab rehydrates with cumulative scores intact *(plan §14.5)*.
- [ ] **V.6 (verify)** Mass disconnect — close 4 of 6 tabs; remaining clients see `AbortedView(MassDisconnect)` with correct message *(plan §14.6)*.
- [ ] **V.7 (verify)** Active-game banner — start PVE, navigate away; banner visible; Resume navigates back into the room *(plan §14.7)*.
- [ ] **V.8 (verify)** Active-game uniqueness — during active PVP, click PVE; UI shows conflict panel with Resume *(plan §14.8)*.
- [ ] **V.9 (verify)** Admin ban — admin bans a user; that user sees "Account unavailable" on next API call *(plan §14.9)*.
- [ ] **V.10 (verify)** Suspension expiry — suspend a player for 30 s; immediately blocked; after 30 s succeeds *(plan §14.10)*.
- [ ] **V.11 (verify)** Leaderboard tabs — switch Pve/Pvp/PvpMultiplayer; URL query updates; data refreshes *(plan §14.11)*.
- [ ] **V.12 (verify)** Reset leaderboard and scoreboard — admin resets Pve; leaderboard tab shows "No scores yet" and scoreboard view shows no completed matches since reset; play a game; both views repopulate *(plan §14.12)*.

---

## Phase T — Testing (Vitest)

> **This phase is NOT auto-implemented.** Tasks are planned here to guide a future testing sprint. Do not merge any task in this phase without an explicit decision to start the testing work. All tasks below are `[ ]` by design.

Testing stack: **Vitest** + **@testing-library/react** + **@testing-library/user-event** + **msw** (Mock Service Worker for API mocking). No Playwright or Cypress in this phase.

### T.0 Test infrastructure

- [ ] **T.0.1** Install dev dependencies: `vitest`, `@vitest/ui`, `@testing-library/react`, `@testing-library/user-event`, `@testing-library/jest-dom`, `msw`, `jsdom`. Update `vite.config.ts` with a `test` block (`environment: 'jsdom'`, `setupFiles: ['src/test/setup.ts']`).
- [ ] **T.0.2** Create `src/test/setup.ts` — imports `@testing-library/jest-dom` matchers and sets up `msw` server with `beforeAll` / `afterEach` / `afterAll` lifecycle hooks.
- [ ] **T.0.3** Create `src/test/handlers.ts` — `msw` request handlers for all `src/api/v2/` endpoints returning minimal valid fixture responses.
- [ ] **T.0.4** Add `"test": "vitest"` and `"test:ui": "vitest --ui"` scripts to `package.json`.

### T.1 Pure logic — game/moves.ts

- [ ] **T.1.1** `moves.test.ts` — `resolveRound`: all 25 combinations produce correct `RoundOutcome` (5 wins, 5 losses, 5 draws — cover each move vs. each).
- [ ] **T.1.2** `moves.test.ts` — `randomMove`: returns a value in `MOVES.map(m => m.id)`.

### T.2 Pure logic — roomReducer.ts

- [ ] **T.2.1** `roomReducer.test.ts` — `REHYDRATE` replaces entire state from a `GameStateDto` fixture.
- [ ] **T.2.2** `roomReducer.test.ts` — `GAME_STARTED` flips `status` to `'Active'` and sets `currentRound`.
- [ ] **T.2.3** `roomReducer.test.ts` — `ROUND_STARTED` clears `currentRound.mySubmittedMove`.
- [ ] **T.2.4** `roomReducer.test.ts` — `ROUND_RESOLVED` pushes to `history` and updates `cumulativeScores`. Second dispatch with same `(roundNumber, resolvedAtUtc)` does NOT push a duplicate.
- [ ] **T.2.5** `roomReducer.test.ts` — stale `ROUND_RESOLVED` with `roundNumber < state.currentRound.number` is ignored.
- [ ] **T.2.6** `roomReducer.test.ts` — `MOVE_SUBMITTED_OPTIMISTIC` sets `mySubmittedMove`; `MOVE_SUBMIT_FAILED` clears it.
- [ ] **T.2.7** `roomReducer.test.ts` — `MOVE_ACKNOWLEDGED` is no-op when `mySubmittedMove` already set.
- [ ] **T.2.8** `roomReducer.test.ts` — `GAME_COMPLETED` sets `status='Completed'` and `finalOutcome`.
- [ ] **T.2.9** `roomReducer.test.ts` — `GAME_ABORTED` sets `status='Aborted'` and `abort`.
- [ ] **T.2.10** `roomReducer.test.ts` — `PARTICIPANT_CONN_CHANGED` updates the correct participant's `connected` flag by GUID.

### T.3 API v2 http helper

- [ ] **T.3.1** `http.test.ts` — successful 200 response returns typed body.
- [ ] **T.3.2** `http.test.ts` — 401 response triggers `tokenExpired` callback.
- [ ] **T.3.3** `http.test.ts` — 403 response throws `ForbiddenError` with parsed `code` and `message`.
- [ ] **T.3.4** `http.test.ts` — 409 response throws `ConflictError` with parsed `code` and `message`.
- [ ] **T.3.5** `http.test.ts` — non-2xx other than above throws `ApiError` with correct `status`.

### T.4 MeContext + useMe

- [ ] **T.4.1** `MeContext.test.tsx` — when authenticated and `me.player != null`, `getMe()` is called once; no `ensureProfile()` call.
- [ ] **T.4.2** `MeContext.test.tsx` — when authenticated and `me.player == null`, `ensureProfile()` calls `POST /v2/Players/me/profile` with no body, then `getMe()` is called a second time.
- [ ] **T.4.3** `MeContext.test.tsx` — `hasRole('rpsls-admin')` returns `true` when realm role is present, `false` when absent.
- [ ] **T.4.4** `MeContext.test.tsx` — `refresh()` re-calls `getMe()` and updates context state.

### T.5 Component rendering

- [ ] **T.5.1** `LeaderboardsPage.test.tsx` — renders loading skeleton initially; after msw handler resolves, renders table rows. Empty response renders empty-state message.
- [ ] **T.5.2** `LeaderboardsPage.test.tsx` — clicking a tab changes the `?mode=` query param and triggers a new fetch.
- [ ] **T.5.2a** `LeaderboardsPage.test.tsx` — switching `view=scoreboard` calls `getScoreboard(mode)` and renders completed-match rows with participants, winner/draw label, final scores, and completed time.
- [ ] **T.5.2b** `LeaderboardsPage.test.tsx` — scoreboard empty response renders the "since the last reset" empty state.
- [ ] **T.5.3** `MovePicker.test.tsx` — all five move buttons are rendered with correct `aria-label`. Clicking one dispatches `onSubmit` with the correct `Move` value and disables all buttons.
- [ ] **T.5.4** `MovePicker.test.tsx` — `disabled` prop renders the "Submitted" stub and no move buttons.
- [ ] **T.5.5** `MovePicker.test.tsx` — Random pick button calls `onSubmit` with a value that is one of the five valid `Move` values.
- [ ] **T.5.6** `LobbyShare.test.tsx` — renders the frontend `/play/join/{joinToken}` URL in the input. Copy button calls `navigator.clipboard.writeText` with that URL, not the API `joinUrl`.
- [ ] **T.5.7** `ActiveGameBanner.test.tsx` — renders Resume link when `me.activeGame` is set and current path differs. Does not render when `activeGame` is null.
- [ ] **T.5.8** `RequireAdmin.test.tsx` — renders children when `hasRole('rpsls-admin')` is `true`. Redirects to `/` when false.
- [ ] **T.5.9** `ConfirmModal.test.tsx` — renders title and message. Clicking Confirm calls `onConfirm`. Clicking Cancel calls `onCancel`. Pressing `Escape` calls `onCancel`.

### T.6 useGameRoom hook

- [ ] **T.6.1** `useGameRoom.test.ts` — on mount, `joinGame` is called and the returned `GameStateDto` seeds the reducer state.
- [ ] **T.6.2** `useGameRoom.test.ts` — `submitMove` dispatches `MOVE_SUBMITTED_OPTIMISTIC`, calls the REST endpoint, and on `ConflictError('move_already_submitted')` does not dispatch `MOVE_SUBMIT_FAILED`.
- [ ] **T.6.3** `useGameRoom.test.ts` — `submitMove` on a non-conflict API error dispatches `MOVE_SUBMIT_FAILED`.
- [ ] **T.6.4** `useGameRoom.test.ts` — `onReconnected` invokes `JoinGameGroup` through `gameClient.joinGame`, dispatches `REHYDRATE`, and only falls back to `getState` when hub rejoin fails.
- [ ] **T.6.5** `useGameRoom.test.ts` — on unmount, SignalR `leaveGame` is called and REST `leave` is not called.

### T.7 Accessibility

- [ ] **T.7.1** `MovePicker.a11y.test.tsx` — `axe` (via `@axe-core/react` or `jest-axe`) reports no violations.
- [ ] **T.7.2** `GameRoomPage.a11y.test.tsx` — `axe` reports no violations for each of the four sub-views rendered with fixture state.
- [ ] **T.7.3** `LeaderboardsPage.a11y.test.tsx` — `axe` reports no violations on populated and empty leaderboard and scoreboard states.
