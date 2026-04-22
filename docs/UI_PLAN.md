# Plan: RPSLS UI Implementation

> **Navigation**: [Index](INDEX.md) · [Backend Plan](BACKEND_PLAN.md) · [API Reference](api/API_REFERENCE.md) · [SignalR Guide](api/SIGNALR_GUIDE.md) · [Game Rules](GAME_RULES.md)

This document is the technical plan for the RPSSL **frontend** (`rpssl-ui/`). It is the consumer-side contract for the v2 backend specified in [BACKEND_PLAN.md](./BACKEND_PLAN.md), driven by the rules in [GAMEPLAY_PLAN.md](./GAMEPLAY_PLAN.md) and the storage shape in [DB_SCHEMA_PLAN.md](./DB_SCHEMA_PLAN.md). Out of scope for this document: backend implementation (already covered), infrastructure, observability.

---

## 0. Anchor decisions (locked)

These shape every section that follows. Any change here forces a rewrite of large parts of the plan.

| Decision | Choice |
|---|---|
| Scope | **Full v2 surface** — PVE, PVP, Multiplayer (lobbies + rooms), leaderboard, admin, profile |
| Existing v1 PVE page | **Removed.** `PvePage.tsx` and `api/pve.ts` deleted. v2 PVE (auth-required) is the only PVE entry point. The v1 backend endpoints stay live (frozen) but the UI no longer calls them. |
| State management | **React Context + hooks** for app/UI state; **`@microsoft/signalr` `HubConnection`** owns realtime game state. No Redux / Zustand / TanStack Query in this iteration. |
| SignalR client | **`@microsoft/signalr`** (official) |
| Routing | `/play/pve`, `/play/pvp/new`, `/play/multiplayer/new`, `/play/join/:joinToken`, `/play/room/:gameGuid` (one route covers both lobby and active game), `/leaderboards`, `/profile`, `/admin`, `/whoami` |
| Lobby ↔ active game | **Single route, single page** — `/play/room/:gameGuid` switches view internally on the `GameStarted` SignalR event. No remount, no reroute. |
| Join-link sharing | **Frontend `/play/join/{joinToken}` URL** with copy-to-clipboard + QR code on the lobby page. The REST join endpoint remains `POST /v2/Games/join/{joinToken}` and is never copied as a browser URL. |
| Player-profile creation | **Silent auto-create** on first authenticated app load (`POST /v2/Players/me/profile` with no body); user can rename later via `/profile` using `PATCH /v2/Players/me/profile`. No interstitial. |
| Round-submission UX | Five large move buttons + visible countdown ring + **"Random pick"** button (client-side `Math.random` over the 5 moves). Single submit, button row disables on click and on `RoundResolved`. |
| Reconnect | `withAutomaticReconnect()` from `@microsoft/signalr`. On every successful reconnect, call `JoinGameGroup(gameGuid)` again and rehydrate from its `GameStateDto`; `GET /v2/games/{guid}/state` is an HTTP fallback, not a replacement for group rejoin. |
| Active-game on app load | **Persistent banner** with "Resume game" link if `/v2/users/me` returns `activeGame`. No auto-redirect. |
| Admin UI | **Minimal**: ban/unban user (by GUID), suspend/unsuspend player (by GUID + until-date), reset leaderboard (per mode). Single `/admin` page, gated by `rpsls-admin` role. |
| Leaderboard | Mode tabs (`Pve` / `Pvp` / `PvpMultiplayer`), top-10 default. **Requires authentication** — the backend enforces `[Authorize(Policy = RpsslPolicies.RequireUser)]`; `/leaderboards` route is behind `<RequireAuth>`. |
| Design system | **Tailwind v4 + custom components.** No shadcn/HeadlessUI. |
| Environment config | **Build-time only.** `src/env.ts` reads `import.meta.env` exclusively — no runtime `window.__env__` injection. Local dev uses `.env.local` (gitignored); Docker image uses `ARG` declarations in `Dockerfile` fed by `build.args` in `docker-compose.yml`. No `docker-entrypoint.sh`; the nginx image runs with a plain `CMD`. |
| Testing | **Out of scope** for this iteration. Manual verification only. |
| i18n & a11y | **`react-i18next` scaffolding shipped with English-only.** All user-facing strings go through `t()`. A11y is first-class: keyboard nav, ARIA roles, focus management on view changes. |
| Responsive | **Mobile-first.** Layout works at 360px through desktop. |
| Out of scope | Spectator mode, rematch, chat, advanced sound/animation, theme customization beyond existing dark/light toggle. |

---

## 1. Architectural rules (non-negotiable)

These extend the conventions already in `rpssl-ui/`.

- **TypeScript strict.** No `any` except at clearly-marked interop boundaries (`@microsoft/signalr` payloads where typing is post-hoc).
- **No comments in code.** Names carry meaning; this plan + JSDoc-free TS types document intent.
- **GUIDs only on the wire.** UI never sees, stores, or transmits internal `int` IDs (matches backend rule).
- **All v2 calls go through one typed client** (`api/v2/`) that auto-attaches the OIDC bearer token and surfaces typed errors (see §3).
- **All hub interaction goes through one client** (`signalr/gameClient.ts`). Components never reference `@microsoft/signalr` directly.
- **All user-facing strings via `t()`.** No string literals in JSX content (attribute strings like `className` are exempt).
- **State updates from realtime events use a single reducer** — no scattered `setState` calls reacting to events. Predictable replays for reconnect rehydration.
- **No new top-level dependencies** beyond the four explicitly listed in §13. Anything else requires updating this plan first.

---

## 2. v1 → v2 migration cleanup

Phase **C** (Cleanup), runs first because it deletes code the rest of the plan replaces.

- Delete `src/pages/PvePage.tsx`.
- Delete `src/api/pve.ts`.
- Delete v1 PVE route from `src/routing/Routes.tsx`.
- Remove the v1 PVE entry from the navbar (`src/components/Navbar.tsx`).
- Keep `src/api/leaderboard.ts` (will be rewritten in §6 to call `/v2/leaderboard`).
- Keep `src/api/client.ts` (will be extended to host the v2 base + auth header logic; see §3).
- Keep `src/game/moves.ts` — update `MoveId` from lowercase (`'rock' | 'paper' | 'scissors' | 'lizard' | 'spock'`) to PascalCase (`'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'`) to match the v2 API wire format exactly. Update all internal usages (`BEATS`, `MOVES` entries, `resolveRound`, `randomMove`) in the same file. No separate mapping layer.
- Backend v1 endpoints (`POST /v1/game/play`, `GET /v1/game/choices`, `GET /v1/game/choice`) remain live and frozen per [BACKEND_PLAN §2](./BACKEND_PLAN.md). The UI may reference `GET /v1/game/choice` only as a documented fallback for the "random pick" button (see §5.4). Default implementation stays client-side.

---

## 3. API client layer (`src/api/v2/`)

A typed, thin wrapper over `fetch`. One module per backend resource; one shared helper for auth + error mapping.

### 3.1 Shared infrastructure

- `src/api/v2/http.ts` exports `apiFetch<TResponse>(path, init?)`:
  - Prepends `import.meta.env.VITE_API_BASE_URL` (baked in at build time — see §0 Environment config).
  - Reads the OIDC access token from the `react-oidc-context` user (passed in via a small `setAccessTokenProvider` so the helper stays framework-agnostic).
  - Sets `Authorization: Bearer <token>` and `Content-Type: application/json`.
  - On `401` calls the registered `tokenExpired` callback (set via `setTokenExpiredCallback`) and then throws `ApiError(401, ...)`. `MeContext` (`MeProvider`) registers both `setAccessTokenProvider` and `setTokenExpiredCallback` on mount — as the highest tree node that makes API calls it is the correct and earliest place to initialise these singletons. React effect ordering guarantees these are set before the first `apiFetch` call. `useApi` no longer sets them; it only returns the `ApiClient` instance.
  - On `403` parses `{ error, message }` and throws a typed `ForbiddenError(code, message)`.
  - On `409` throws `ConflictError(code, message)`.
  - On other non-2xx throws `ApiError(status, code?, message)`.
- `src/api/v2/types.ts` mirrors backend DTOs verbatim:
  - `MeDto`, `UserDto`, `PlayerDto`, `GameDto`, `LobbyDto`, `GameStateDto`, `RoundStateDto`, `LeaderboardEntryDto`, `BanRequest`, `SuspendRequest`, `ResetLeaderboardRequest`, `CreateMultiplayerRequest`, `SubmitMoveRequest`.
  - `GameMode = 'Pve' | 'Pvp' | 'PvpMultiplayer'`, `Move = 'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'`, `MatchResult = 'Win' | 'Loss' | 'Draw'`, `AbortReason = 'LobbyTimeout' | 'HostLeft' | 'MassDisconnect' | 'Admin' | 'PlayerAbandoned'`, `GameStatus = 'Pending' | 'Active' | 'Completed' | 'Aborted'`, `RoundState = 'WaitingForMoves' | 'Resolving' | 'Resolved'`.

### 3.2 Resource modules

| File | Functions |
|---|---|
| `api/v2/users.ts` | `getMe()`, `deactivateMe()`, `reactivateMe()` |
| `api/v2/players.ts` | `ensureProfile()`, `updateDisplayName(displayName)`, `deactivateMyProfile()`, `reactivateMyProfile()` |
| `api/v2/games.ts` | `startPve() → GameDto`, `startPvp() → LobbyDto`, `startMultiplayer(expectedPlayers) → LobbyDto`, `joinByToken(joinToken) → { gameGuid }` from the API `GameDto \| LobbyDto`, `leave(gameGuid)`, `submitMove(gameGuid, roundNumber, move)`, `getState(gameGuid) → GameStateDto` |
| `game/shareLinks.ts` | `buildLobbyShareUrl(joinToken) → ${window.location.origin}/play/join/{joinToken}` |
| `api/v2/leaderboard.ts` | `getTop(mode, top=10)`, `getScoreboard(mode)`, `reset(mode, reason?)` |
| `api/v2/admin.ts` | `banUser(userGuid, reason)`, `unbanUser(userGuid)`, `suspendPlayer(playerGuid, until, reason)`, `unsuspendPlayer(playerGuid)` |

> **Return-type rule**: `startPvp()` and `startMultiplayer()` return flat `LobbyDto` directly (not wrapped in `{ game, lobby }`). The API `POST /v2/Games/join/{joinToken}` returns flat `GameDto` if the join filled the lobby (game is now Active), or flat `LobbyDto` if the lobby is still waiting (multiplayer mid-fill). The UI wrapper consumes only `gameGuid` because both shapes include it.

> **Share-link rule**: `joinToken` is canonical. The browser-share link shown in the UI is `${window.location.origin}/play/join/${joinToken}`. The UI must not copy the backend API endpoint (`/v2/Games/join/{joinToken}`) as a browser link, even if the API `joinUrl` field points at that endpoint.

Each function returns the typed DTO and throws typed errors — UI components never deal with raw `Response`.

---

## 4. Real-time client (`src/signalr/`)

### 4.1 `gameClient.ts`

- Owns a single `HubConnection` instance, lazily built on first use.
- Builds against `${VITE_API_BASE_URL}/hubs/game` with `accessTokenFactory` reading from the same OIDC source as the REST helper.
- `withAutomaticReconnect([0, 1000, 2000, 5000, 10000])` (then gives up; UI shows a "reconnect failed" banner).
- Exposes:
  ```ts
  connect(): Promise<void>;
  disconnect(): Promise<void>;
  joinGame(gameGuid: string): Promise<GameStateDto>;
  leaveGroup(gameGuid: string): Promise<void>;
  on<TEventName>(event, handler): UnsubscribeFn;
  ```
- Server→client events typed as a discriminated union in `src/signalr/events.ts`:
  - `LobbyState`, `GameStarted`, `RoundStarted`, `RoundResolved`, `MoveAcknowledged`, `ParticipantConnectionChanged`, `GameCompleted`, `GameAborted`.
  - **Payload alignment with backend `HubDtos`** (see [backend plan §6 corrected DTO shapes](../docs/BACKEND_PLAN.md)):
  - `RoundStarted: { roundNumber: number; deadlineAt: string; connectedPlayerGuids: string[] }` — field is `deadlineAt`, **not** `deadline`. `connectedPlayerGuids` lists which players were online at round start.
    - `GameStarted` payload is `GameStartedDto` (slim custom shape) — **not** `GameStateDto`. The reducer's `GAME_STARTED` handler must map from `GameStartedDto` via a dedicated mapper, not `mapGameStateToRoomState`. `firstRound` is a `RoundStartedDto`, including `connectedPlayerGuids`; the current UI may ignore that array.
    - `GameCompleted` payload is `GameCompletedDto` (slim custom shape) — **not** `GameStateDto`. The reducer's `GAME_COMPLETED` handler maps from `GameCompletedDto` via a dedicated mapper.
    - `MoveAcknowledged: { roundNumber: number }` — delivered to the submitting connection only (not the group).
    - `RoundResolved: { roundNumber: number; isDraw: boolean; moves: PlayerMoveResultView[]; scores: { playerGuid: string; cumulativeScore: number }[]; resolvedAtUtc: string }` — `scores` entries carry `cumulativeScore`, not `totalScore`/`roundsWon`; `moves[].move` is `null` for timed-out players.
- `submitMove` is **not** a hub method — moves are submitted via REST (`POST /v2/Games/{guid}/rounds/{n}/move`). The hub sends `MoveAcknowledged` only to the submitting client after the server records the move.

### 4.2 `useGameRoom.ts` hook

- Input: `gameGuid: string`.
- On mount: `joinGame(guid)` → seeds reducer with `GameStateDto`. Subscribes to all realtime events; each event dispatches a typed action.
- `JoinGameGroup(gameGuid)` is subscribe/rejoin only for an existing participant. First-time joins always go through `POST /v2/Games/join/{joinToken}` from `/play/join/{joinToken}`.
- On `onreconnected`: calls `JoinGameGroup(gameGuid)` again and dispatches `Rehydrate` from the returned snapshot. If hub rejoin fails but HTTP is still available, `GET /v2/games/{guid}/state` can be used to render a read-only error/recovery state, but it does not resubscribe to group events.
- On unmount caused by refresh/remount: unsubscribe and call SignalR `LeaveGameGroup` only. Do **not** call REST `POST /leave`.
- Explicit Leave button and confirmed in-app navigation away call REST `POST /leave` and then `LeaveGameGroup`.
- In-app navigation away from `/play/room/:gameGuid` opens a confirmation modal. Confirm leaves the game and continues navigation; cancel keeps the user in the room. Browser refresh preserves the game for resume.
- **Error handling in `setup()`**: distinguish hub method failures (e.g. `HubException` thrown by `joinGame()`) from WebSocket-level connection failures. Hub method failures must **not** show the generic "Connection lost" / "Retry connection" banner — the WebSocket is still live and `connect()` retry won't help. Instead, show a "Could not join game" error state with a **Go home** link (`connection: 'join_failed'`). Only WebSocket-level failures (transport closed) trigger `CONNECTION_STATUS_CHANGED: 'failed'` and the retry banner.
- **Subscription ordering**: all `gameClient.on(...)`, `gameClient.onReconnecting(...)`, `gameClient.onReconnected(...)`, and `gameClient.onFailed(...)` calls **must** be placed BEFORE the `await gameClient.joinGame(gameGuid)` call. `connection.on()` does not buffer missed events; any event that fires during the `joinGame()` round-trip will be silently dropped if the handler is not yet registered. PVE rounds auto-resolve in ~200 ms, so all events can complete before `joinGame()` returns.
- Returns `{ state, submitMove, leave, connectionStatus }` where `state` is the discriminated `RoomState` (see §5.2). `submitMove(move: Move, roundNumber: number)` calls REST (`POST /v2/Games/{guid}/rounds/{n}/move`); the subsequent `MoveAcknowledged` SignalR event confirms server receipt and drives `MOVE_ACKNOWLEDGED` in the reducer.

---

## 5. Pages & components
### 5.0 Shared components

Reusable atoms and composites built before the pages and views that consume them. No string literals anywhere — all labels go through `t()`. All are Tailwind-only and mobile-first.

**Shared page atoms** (Phase P.0 — available to all REST pages):

| Component | File | Used by |
|---|---|---|
| `TabBar` | `src/components/shared/TabBar.tsx` | `LeaderboardsPage` |
| `LoadingSkeleton` | `src/components/shared/LoadingSkeleton.tsx` | `LeaderboardsPage` |
| `EmptyState` | `src/components/shared/EmptyState.tsx` | `LeaderboardsPage`, `AdminPage` |
| `ConfirmModal` | `src/components/ConfirmModal.tsx` | `ProfilePage`, `AdminPage` |

**Shared game-creation pieces** (Phase G.0 — shared by all game-start pages):

| Piece | File | Used by |
|---|---|---|
| `ActiveGameConflict` | `src/components/game/ActiveGameConflict.tsx` | `PvePage`, `CreatePvpPage`, `CreateMultiplayerPage` |
| `useCreateGame` | `src/hooks/useCreateGame.ts` | `PvePage`, `CreatePvpPage`, `CreateMultiplayerPage` |

**Shared game atoms** (Phase R.0 — shared by all `GameRoomPage` sub-views):

| Component | File | Used by |
|---|---|---|
| `ConnectionDot` | `src/components/game/ConnectionDot.tsx` | `LobbyView`, `ActiveView`, `Scoreboard` |
| `OutcomeBadge` | `src/components/game/OutcomeBadge.tsx` | `CompletedView`, `RoundHistoryStrip` |
| `Scoreboard` | `src/components/game/Scoreboard.tsx` | `ActiveView`, `CompletedView` |
| `MoveButton` | `src/components/game/MoveButton.tsx` | `MovePicker` |
| `RoundHistoryStrip` | `src/components/game/RoundHistoryStrip.tsx` | `ActiveView` |
| `ParticipantList` | `src/components/game/ParticipantList.tsx` | `LobbyView` |

### 5.1 Routing (`src/routing/Routes.tsx`)

```text
/                       → RootRedirect (auth-aware)
/login                  → LoginPage (existing)
/leaderboards           → LeaderboardsPage (rewritten, §6.3)
/play/pve               → PvePage (new, §5.3)
/play/pvp/new           → CreatePvpPage (new)
/play/multiplayer/new   → CreateMultiplayerPage (new)
/play/join/:joinToken   → JoinPage (new) — calls joinByToken, redirects to /play/room/:gameGuid
/play/room/:gameGuid    → GameRoomPage (new, §5.2) — lobby + active game
/profile                → ProfilePage (new, §6.1)
/admin                  → AdminPage (new, §6.2) — RequireAdmin guard
/whoami                 → WhoAmIPage (existing, kept for diagnostics)
```

All `/play/*`, `/profile`, and `/leaderboards` are wrapped in `<RequireAuth>` (unauthenticated visitors are redirected to `/login`). The leaderboard API endpoint (`GET /v2/Leaderboard/{mode}/{top?}`) requires a valid bearer token — the backend enforces `[Authorize(Policy = RpsslPolicies.RequireUser)]` on the controller. `/admin` is wrapped in a new `<RequireAdmin>` guard that checks for the `rpsls-admin` realm role on the parsed JWT.

### 5.2 `GameRoomPage` (the heart of the UI)

The single page that hosts the lobby and the active game. Internal `view = 'lobby' | 'active' | 'completed' | 'aborted'` derived from `state.status`.

**Reducer state shape (`RoomState`):**
```ts
type RoomState = {
  gameGuid: string;
  mode: GameMode;
  status: GameStatus;
  expectedPlayers: number;
  totalRounds: number;
  participants: ParticipantView[];
  lobbyDeadlineUtc?: string;
  joinToken?: string;
  joinUrl?: string;
  currentRound?: { number: number; deadlineUtc: string; mySubmittedMove?: Move };
  history: RoundResultView[];
  cumulativeScores: Record<string /* playerGuid */, number>;
  finalOutcome?: { perPlayer: Record<string, MatchResult>; isDraw: boolean };
  abort?: { reason: AbortReason; statsImpact: string };
  connection: 'connected' | 'reconnecting' | 'disconnected' | 'failed' | 'join_failed';
};
```

**Sub-views:**
- `LobbyView` — visible while `status === 'Pending'`. Shows: participants list with seat numbers + connection dots, expected/current count, countdown to `lobbyDeadlineUtc`, share panel (URL + QR + copy button) only if I am the initiator. Buttons: **Leave lobby**.
- `ActiveView` — visible while `status === 'Active'`. Shows: round number / total rounds, countdown ring to `currentRound.deadlineUtc`, scoreboard (`cumulativeScores` joined to `participants`), opponent connection dots, and the **MovePicker** (§5.4). After my submission, MovePicker collapses to a "Waiting for opponents" state with their submission counters (no move reveal until `RoundResolved`). On every `RoundResolved`, the page slides the resolved row into a "Round X" history strip with the moves + outcome badge.
- `CompletedView` — visible while `status === 'Completed'`. Final scoreboard, per-player Win/Loss/Draw badge, link to leaderboard.
- `AbortedView` — visible while `status === 'Aborted'`. Big abort reason + plain-language explanation of stats impact derived from `state.abort.reason` (LobbyTimeout/MassDisconnect/PlayerAbandoned → "Loss recorded on your stats."; HostLeft/Admin → "No stats impact."), link back to home.

**Realtime → state mapping:**
| Event | Reducer action | Effect |
|---|---|---|
| `Rehydrate` (on reconnect) | `REHYDRATE` | Replace whole state from `GameStateDto`. |
| `LobbyState` | `LOBBY_STATE` | Replace pending-lobby participants, expected player count, and lobby deadline. |
| `GameStarted` | `GAME_STARTED` | `status='Active'`, set `currentRound`, `totalRounds`, `participants`. View flips. Mapped from `GameStartedDto` via `mapGameStartedToRoomUpdate()` — **not** via `mapGameStateToRoomState`. |
| `RoundStarted` | `ROUND_STARTED` | Set `currentRound`, clear `mySubmittedMove`. |
| `RoundResolved` | `ROUND_RESOLVED` | Push to `history`, update `cumulativeScores`. |
| `MoveAcknowledged` | `MOVE_ACKNOWLEDGED` | Confirm server receipt of own move; no-op if `mySubmittedMove` already set optimistically. |
| `ParticipantConnectionChanged` | `PARTICIPANT_CONN_CHANGED` | Update one participant’s `connected` flag. |
| `GameCompleted` | `GAME_COMPLETED` | `status='Completed'`, set `finalOutcome`. Mapped from `GameCompletedDto` via `mapGameCompletedToRoomUpdate()` — **not** via `mapGameStateToRoomState`. |
| `GameAborted` | `GAME_ABORTED` | `status='Aborted'`, set `abort`. |

`LobbyState` is the realtime pending-lobby update event. The UI subscribes to it for multiplayer lobbies so participant lists update before the game starts.

### 5.3 `PvePage`

Thin wrapper that calls `startPve()`, then navigates to `/play/room/:gameGuid`. If a `409 active_game_exists` is returned, it shows "You already have an active game" with a Resume button using `ConflictError.activeGame.gameGuid` first, then `MeDto.activeGame` as fallback. Same pattern for `CreatePvpPage` and `CreateMultiplayerPage` (the latter has a 3..9 selector).

### 5.4 `MovePicker` component

- Composes five `<MoveButton>` atoms (§5.0) in a responsive grid (2 cols ≥ sm, 5 cols ≥ md). Each `<MoveButton>` is fully self-contained: it handles its own `aria-label`, `aria-pressed`, `disabled`, and `onSelect` callback. `MovePicker` only manages selection state and forwards to the parent's `submitMove`.
- A 6th **Random pick** button picks one of the five uniformly via client-side `Math.random()` and submits it. (Out-of-scope alternative: call `GET /v1/game/choice` — documented but not used by default to avoid extra network hops.)
- A circular SVG countdown ring shows time left until `currentRound.deadlineUtc`, recomputed from a single `requestAnimationFrame` loop (one timer per page, not per button).
- On click: optimistic dispatch sets `mySubmittedMove`, calls `submitMove(...)`, on `409 move_already_submitted` it logs and trusts the server (`mySubmittedMove` stays). On other failures, reverts + toast.
- After submit, the picker shows a "Submitted: ROCK — waiting for X opponents" stub. On `RoundResolved` it disappears (replaced by the round-history slide-in).

### 5.5 `LobbyShare` component

- Two side-by-side panels on ≥ sm, stacked on mobile.
- Left: large copy-to-clipboard input pre-filled with the frontend share URL derived from `joinToken` via `buildLobbyShareUrl()`, copy-button uses `navigator.clipboard.writeText` with a toast confirmation. Ignore the API `joinUrl` for browser sharing unless it already points to `/play/join/{joinToken}` on the current UI origin.
- Right: SVG QR code rendered locally — pull a tiny QR generator (no runtime network call). See §13 for the dependency choice.

### 5.6 `ActiveGameBanner`

Mounted in the global layout. Reads `activeGame` from the cached `MeDto` (see §7). When present and the user is not currently on `/play/room/:activeGame.gameGuid`, shows a sticky banner: "You have a game in progress — Resume". Click navigates. Dismiss does NOT clear it (prevents losing track of an in-progress game); it re-appears on next route change.

### 5.7 `Navbar` updates

- Add: **Play** (dropdown: PVE / PVP / Multiplayer) → routes to `/play/pve` etc.
- Existing: Leaderboards, theme toggle, login/logout.
- New: **Profile** link.
- New: **Admin** link rendered only if user has `rpsls-admin` role.

---

## 6. Other pages

### 6.1 `ProfilePage` (`/profile`)

- Renders `MeDto`. Editable: `displayName` (calls the profile update flow, which sends `PATCH /v2/Players/me/profile` with a non-empty display name). Silent profile bootstrap uses `POST /v2/Players/me/profile` with no body.
- Action buttons: **Deactivate player profile**, **Deactivate user account** (each with a confirmation modal). Reactivate counterparts shown when already inactive.

### 6.2 `AdminPage` (`/admin`)

- Three self-contained form sections on one page, each is a component with its own local state and error display:
  1. **Ban user** — `userGuid` + `reason` → `banUser`. Unban user form below.
  2. **Suspend player** — `playerGuid` + `until` (datetime-local) + `reason` → `suspendPlayer`. Unsuspend player form below.
  3. **Reset leaderboard** — `mode` select + optional `reason` → opens `<ConfirmModal>` (§5.0) → on confirm calls `reset`. Modal shows the mode being reset. The same reset action also clears that mode's scoreboard view because the backend filters scoreboard matches after the latest reset timestamp.
- Each successful action shows a success toast and clears the form. Errors render inline below the triggering field.
- Uses `<ConfirmModal>` (§5.0) for the leaderboard reset confirmation.

### 6.3 `LeaderboardsPage` (rewritten)

- **Auth-required page** — `/leaderboards` route is behind `<RequireAuth>`; unauthenticated visitors are redirected to `/login`. The backend enforces authentication on `GET /v2/Leaderboard/{mode}/{top?}`.
- Three tabs via `<TabBar>` (§5.0): Pve / Pvp / PvpMultiplayer. URL stores active tab in query: `?mode=Pvp`.
- Each tab fetches `getTop(mode, 10)`. Shows `<LoadingSkeleton>` (§5.0) while fetching; shows `<EmptyState>` (§5.0) with "No scores yet — go play a game." when the array is empty.
- Columns: Rank, Display name (or username if no display name), Wins, Losses, Draws, Points, Games played.

### 6.4 `LeaderboardsPage` scoreboard mode

Scoreboard is a second view inside `/leaderboards`, not a separate route.

| UI concern | Planned behavior |
|------------|------------------|
| Route state | Preserve the existing `?mode=Pve|Pvp|PvpMultiplayer` query param and add `view=leaderboard|scoreboard`; default is `view=leaderboard&mode=Pve`. |
| Navigation | Render a top-level two-option tab group: **Leaderboard** and **Scoreboard**. The existing mode tabs remain visible under both views. |
| Data fetch | `src/api/v2/leaderboard.ts` adds `getScoreboard(mode)`, calling `GET /v2/Leaderboard/{mode}/scoreboard`. The endpoint returns at most 10 completed matches. |
| DTOs | `src/api/v2/types.ts` adds `ScoreboardMatchDto` and `ScoreboardParticipantDto` mirroring the scoreboard response schema in [API Reference §Leaderboard](api/API_REFERENCE.md#leaderboard). |
| Table/card content | Show mode, completed time, participants, winner/draw result, and final scores. Use responsive cards on narrow screens and a table on wider screens if that keeps the layout clearer. |
| Empty state | When the latest reset timestamp hides all completed matches for the mode, show "No recent results since the last reset." |
| Admin reset | Do not add a new reset endpoint. The existing Admin reset form resets the selected mode's aggregate leaderboard and scoreboard together. Update the Admin copy and confirmation text to say "leaderboard and scoreboard". |
| Error handling | Reuse the same loading, empty, and error patterns as the leaderboard table. |

---

## 7. Auth + identity (`src/auth/` + `src/hooks/useCurrentUser.ts`)

- Existing `oidcConfig.ts` stays.
- New `useMe()` hook:
  - First authenticated render: `getMe()`, then if `me.player == null` immediately call the no-body profile ensure endpoint (`POST /v2/Players/me/profile`) then re-fetch `getMe()`. Cache result in a `MeContext` for the session.
  - Exposes `{ me, meReady, refresh, hasRole(role: 'rpsls-user' | 'rpsls-admin') }`.
- **`meReady` gate**: `MeContext` tracks a `meReady: boolean` flag (initially `false`) that flips to `true` in the `finally` block of `fetchMe` — whether the call succeeded, failed, or the account was banned. It resets to `false` on sign-out. `<RequireAuth>` reads `meReady` from context and renders `<LoadingScreen />` until it is `true`. This guarantees no protected page renders before the `/v2/users/me` call (and the silent `ensureProfile` if needed) has completed, so user account creation is always fully initialised before the user can interact with any page.
- `RequireAuth` (existing) guards routes; new `RequireAdmin` composes `RequireAuth` + `hasRole('rpsls-admin')` check.
- Token refresh handled by `react-oidc-context` automatically; the API helper always reads the current token at call time.
- **Logout** — `useCurrentUser.logout()` does **not** use `auth.signoutRedirect()`. Keycloak 26 rejects the `id_token_hint` that `oidc-client-ts` appends when the server-side session has expired, producing an "Invalid parameter" error screen. Instead, logout: (1) calls `auth.removeUser()` to clear all local OIDC state; (2) redirects the browser to `/realms/rpsls/protocol/openid-connect/logout?client_id=rpsls-ui&post_logout_redirect_uri=…`. Keycloak uses its own session cookie to terminate the SSO session; `id_token_hint` is not needed. See [ADR-0013](../docs/adr/ADR-0013-keycloak26-logout-without-id-token-hint.md).

---

## 8. State management & data flow

- **REST data**: fetched on demand inside hooks (`useMe`, `useLeaderboard`); no global cache library. We accept that leaderboard and scoreboard refetch on view or mode switch (cheap, top-10).
- **Realtime data**: owned by `useGameRoom` reducer (§4.2). The reducer is the **single writer** to `RoomState`.
- **Cross-cutting UI state** (toasts, modal stack, theme): existing `useUI` context.
- **No optimistic state for moves** beyond `mySubmittedMove` (so the picker collapses immediately); all other state changes wait for the server.

---

## 9. Concurrency & ordering on the client

- The reducer ignores any event whose `roundNumber < state.currentRound.number` (stale event after rehydrate).
- `Rehydrate` always wins for canonical current state. Current backend `GameStateDto` does not include resolved-round history, so a hard refresh preserves scores and current round but not the local round-history strip. The reducer still accepts an optional `rounds` array for forward compatibility and dedupes repeated `RoundResolved` entries by `roundNumber`.
- Submit-move is idempotent on the wire: `409 move_already_submitted` is treated as success in the reducer (the server already has our move).

---

## 10. Error handling & UX

- Global `ToastProvider` (existing) shows error toasts for unhandled API errors via a top-level `<ErrorBoundary>` + the typed-error catch in `apiFetch`.
- Specific error codes get specific UX:
  - `403 user_banned` / `user_inactive` / `player_inactive` / `player_suspended` → full-screen "Account unavailable" view with the reason. Logout button.
  - `409 active_game_exists` → contextual "You already have an active game" panel with **Resume**. Use the `activeGame` payload preserved on `ConflictError` first; fall back to `MeDto.activeGame`.
  - `409 move_already_submitted` → silent; reducer trusts server.
  - SignalR `failed` (after auto-reconnect gives up) → top-of-page banner with **Retry** button calling `connect()` again.

---

## 11. i18n & a11y

- `src/i18n/index.ts` initialises `react-i18next` with English-only resource bundle in `src/i18n/locales/en.json`. Namespaces: `common`, `game`, `lobby`, `leaderboard`, `admin`, `errors`.
- All user-visible text passes through `t('key')`. PRs blocked on raw string literals in JSX content (lint rule TBD; manual review for now).
- A11y commitments:
  - Every interactive element keyboard-reachable in tab order.
  - Move buttons have `aria-label` (e.g. "Submit Rock") and `aria-pressed` after selection.
  - Countdown ring has an `aria-live="polite"` text label ("8 seconds left") that updates every second, not every animation frame.
  - On view change (lobby → active → completed), focus moves to the new view's heading.
  - Toasts use `role="status"` (non-interrupting) or `role="alert"` (errors).

---

## 12. Phase plan

| Phase | Deliverable | Depends on |
|---|---|---|
| **C — Cleanup** | v1 PVE removal (§2). | — |
| **B — Base** | `apiFetch`, types, `MeContext`, `useMe`, silent profile bootstrap, `RequireAdmin`, `i18n` scaffold, `ActiveGameBanner`. | C |
| **N — Navigation** | Routes + Navbar updates, page stubs. | B |
| **P — Pages (REST)** | `ProfilePage`, `LeaderboardsPage` rewrite, `AdminPage`. | B, N |
| **G — Game create** | `PvePage`, `CreatePvpPage`, `CreateMultiplayerPage`, `JoinPage` (REST flows that land on the room route). | B, N |
| **R — Realtime** | `signalr/gameClient.ts`, `useGameRoom`, reducer, `LobbyView`, `ActiveView`, `CompletedView`, `AbortedView`, `MovePicker`, `LobbyShare`. | B, G + backend Phases R/S/H done |
| **V — Verification** | Manual run-through of §14 flows on a real backend. | All above |

C, B, N can be merged before any backend v2 endpoint exists (mock REST). P/G/R require the matching backend phases.

---

## 13. Dependencies to add

| Package | Version (target) | Purpose |
|---|---|---|
| `@microsoft/signalr` | latest 8.x | Hub client for `/hubs/game` |
| `react-i18next` + `i18next` | latest | i18n scaffolding |
| `qrcode.react` | latest | Local SVG QR rendering for lobby share |

No others. Anything beyond this list updates the plan first.

---

## 14. Manual verification flows

These mirror [BACKEND_PLAN §11](./BACKEND_PLAN.md) walk-throughs from the UI side.

1. **Authenticated PVE** — log in, click Play → PVE, play five rounds, see scoreboard and leaderboard updated on `/leaderboards`.
2. **PVP auto-start** — open two browsers (two users); A creates PVP, copies join URL, B opens it; B is taken to lobby, then auto-flips to active for both; play through.
3. **PVP lobby timeout** — A creates PVP, waits 2 minutes; sees `GameAborted(LobbyTimeout)` view with "Loss recorded" message; banner clears; `/leaderboards` shows `losses += 1`.
4. **Multiplayer 5-player** — host creates, four others join via QR (mobile), game auto-starts at fifth join.
5. **Mid-game disconnect + reconnect** — refresh one player's tab mid-round; observe `ParticipantConnectionChanged` on others; reconnected tab calls `JoinGameGroup(gameGuid)` again and re-renders correctly with cumulative scores intact.
6. **Mass disconnect** — close 4 of 6 tabs; observe `GameAborted(MassDisconnect)` on remaining clients with default-loss message.
7. **Active-game banner** — start a PVE game, navigate away to `/leaderboards`; banner visible; click Resume → land back in room.
8. **Active-game uniqueness** — while in an active PVP, click Play → PVE; UI shows "You already have an active game" with Resume.
9. **Refresh preservation** — refresh `/play/room/:gameGuid`; no REST leave call fires, the room rehydrates, and the active-game banner still resumes to the same game.
10. **Confirmed leave** — click Leave or navigate away through the app; confirm modal appears. Cancel keeps the user in the room. Confirm calls REST leave, but attempting to start/join a different game still shows `active_game_exists` until the original game is terminal.
11. **Admin ban** — admin user opens `/admin`, bans a user GUID; that user is logged out / sees "Account unavailable" on next API call.
12. **Suspension expiry** — suspend a player until now+30s; player tries to start a game immediately → blocked with reason; after 30s → succeeds (lazy clear on backend).
13. **Leaderboard tabs** — switch Pve/Pvp/PvpMultiplayer; URL query updates; data refreshes.
14. **Reset leaderboard and scoreboard** — admin resets Pve mode; non-admin's leaderboard tab shows "No scores yet" and scoreboard view shows no completed matches since reset; play a game → both views repopulate.

---

## 15. Out of scope

- Spectator mode, rematch / lobby reuse after game ends, in-game chat.
- Sound effects / advanced animations beyond Tailwind transitions.
- Theme customization beyond the existing dark/light toggle.
- Automated tests (Vitest, RTL, Playwright). Manual verification per §14 only this iteration.
- Multi-locale i18n content — scaffold only; only English shipped.
- Service worker / PWA / offline mode.

---

## 16. Open items

These are NOT blocking; each needs a one-paragraph spike during implementation.

- ~~**O.1**~~ **RESOLVED** — Profile bootstrap and rename are separate API contracts. `POST /v2/Players/me/profile` has no body and ensures a player profile exists (seeding `display_name` from JWT `preferred_username`). `PATCH /v2/Players/me/profile` updates `displayName` and validates it as non-empty, 2–64 chars.
- ~~**O.2**~~ **RESOLVED** — `JoinGameGroup` returns a full `GameStateDto` (confirmed by SignalR guide). `useGameRoom` seeds the reducer from that snapshot; no additional REST call on mount.
- **O.3** Rate-limit / debounce strategy for the `MovePicker` "Random pick" button if the user clicks it repeatedly before the first server response. Current plan: button disables on first click like the manual buttons.
- **O.4** Whether reconnect-after-game-aborted should preserve the AbortedView or kick the user back home. Current plan: keep AbortedView until they navigate.
- **O.5** Behavior when `GET /v2/users/me` returns an `activeGame` whose `joinToken` is still valid (Pending lobby). The Resume banner should land them in the lobby view of `GameRoomPage` — confirm `getState` returns enough to render the lobby for the host.
- ~~**O.6**~~ **RESOLVED** — Current backend `GameStateDto` does **not** include a resolved-round `rounds` array. The API reference intentionally omits it. UI hard refresh rehydrates the current scoreboard and current round; locally collected history is best-effort only.
