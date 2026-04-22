# Database Reference — RPSSL

> **Navigation**: [Index](INDEX.md) · [Architecture](ARCHITECTURE.md) · [Developer Guide](DEVELOPER_GUIDE.md) · [API Reference](api/API_REFERENCE.md) · [Deployment](DEPLOYMENT.md)

> 📊 **Interactive ER Diagram**: [docs/diagrams/er-diagram.html](diagrams/er-diagram.html)

---

## 1. ER Diagram

```mermaid
erDiagram
    users {
        int id PK
        uuid guid UK
        uuid external_id "NULL for COMPUTER"
        varchar username
        varchar email
        boolean is_inactive
        boolean is_banned
        text ban_reason
        timestamptz banned_at
        int banned_by_user_id FK
        timestamptz created_at
        timestamptz updated_at
    }

    players {
        int id PK
        uuid guid UK
        int user_id FK
        varchar display_name
        boolean is_inactive
        boolean is_suspended
        timestamptz suspended_until
        text suspension_reason
        int suspended_by_user_id FK
        timestamptz created_at
        timestamptz updated_at
    }

    player_stats {
        int id PK
        uuid guid UK
        int player_id FK
        smallint game_mode
        int total_wins
        int total_losses
        int total_draws
        int games_played
        timestamptz created_at
        timestamptz updated_at
    }

    games {
        int id PK
        uuid guid UK
        smallint game_mode
        smallint total_rounds
        smallint status
        boolean is_draw
        int initiator_player_id FK
        smallint expected_players
        uuid join_token UK
        timestamptz lobby_deadline
        smallint abort_reason
        timestamptz started_at
        timestamptz completed_at
        timestamptz created_at
        timestamptz updated_at
    }

    game_participants {
        int id PK
        uuid guid UK
        int game_id FK
        int player_id FK
        smallint seat_number
        int total_score
        smallint rounds_won
        smallint rounds_lost
        smallint rounds_drawn
        smallint match_result
        boolean is_connected
        timestamptz disconnected_at
        timestamptz left_at
        timestamptz joined_at
        timestamptz created_at
        timestamptz updated_at
    }

    rounds {
        int id PK
        uuid guid UK
        int game_id FK
        smallint round_number
        smallint state
        boolean is_draw
        timestamptz started_at
        timestamptz deadline_at
        timestamptz resolved_at
        timestamptz played_at
        timestamptz created_at
        timestamptz updated_at
    }

    round_moves {
        int id PK
        uuid guid UK
        int round_id FK
        int player_id FK
        smallint move
        smallint points_earned
        smallint round_result
        timestamptz submitted_at
        timestamptz created_at
        timestamptz updated_at
    }

    leaderboard {
        int id PK
        uuid guid UK
        int player_id FK
        smallint game_mode
        int total_wins
        int total_losses
        int total_draws
        int total_points
        int games_played
        boolean is_active
        timestamptz created_at
        timestamptz updated_at
    }

    leaderboard_resets {
        int id PK
        uuid guid UK
        smallint game_mode
        int reset_by_user_id FK
        text reason
        timestamptz reset_at
        timestamptz created_at
        timestamptz updated_at
    }

    users ||--o{ players : "user_id"
    users ||--o| users : "banned_by_user_id (nullable)"
    players ||--o| users : "suspended_by_user_id (nullable)"
    players ||--o{ player_stats : "player_id"
    players ||--o{ game_participants : "player_id"
    players ||--o{ games : "initiator_player_id"
    players ||--o{ round_moves : "player_id"
    players ||--o{ leaderboard : "player_id"
    games ||--o{ game_participants : "game_id"
    games ||--o{ rounds : "game_id"
    rounds ||--o{ round_moves : "round_id"
    users ||--o{ leaderboard_resets : "reset_by_user_id"
```

---

## 2. Table Reference

### `users`

Auth identity. One row per human user or the seeded COMPUTER account.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `int IDENTITY BY DEFAULT` | No | Surrogate PK. `BY DEFAULT` allows seeding COMPUTER at `id=1`. |
| `guid` | `uuid` | No | Unique. App supplies ULID/UUIDv7. External-facing identifier. |
| `external_id` | `uuid` | **Yes** | Keycloak `sub` claim. `NULL` only for the COMPUTER seed row. |
| `username` | `varchar(64)` | No | From Keycloak `preferred_username`. |
| `email` | `varchar(128)` | Yes | From Keycloak `email`. |
| `is_inactive` | `boolean` | No | User-controlled self-deactivation. Hides user from all surfaces. |
| `is_banned` | `boolean` | No | Admin-imposed permanent ban. Blocks all system access. |
| `ban_reason` | `text` | Yes | Human-readable reason set by admin. |
| `banned_at` | `timestamptz` | Yes | When the ban was applied. |
| `banned_by_user_id` | `int → users` | **Yes** | Nullable FK exception (see conventions). |
| `created_at` | `timestamptz` | No | Set by DB default `now()`. |
| `updated_at` | `timestamptz` | Yes | Set by app on every write. |

**Index**: `ix_users_external_id` on `external_id WHERE external_id IS NOT NULL`.

---

### `players`

Game profile. 1:1 with `users`. Created explicitly via `POST /v2/Players/me/profile` — not auto-created on login.

| Column | Type | Nullable | Notes |
|--------|------|----------|-------|
| `id` | `int IDENTITY BY DEFAULT` | No | `BY DEFAULT` to allow seeding COMPUTER at `id=1`. |
| `guid` | `uuid` | No | External-facing identifier. |
| `user_id` | `int → users` | No | UNIQUE — 1:1 with users. |
| `display_name` | `varchar(64)` | Yes | Chosen by the player. Falls back to `username` in API responses. |
| `is_inactive` | `boolean` | No | User-controlled. Hides from `vw_leaderboard` (reversible). |
| `is_suspended` | `boolean` | No | Admin-imposed temporary cooldown. Blocks gameplay only. |
| `suspended_until` | `timestamptz` | Yes | When the suspension expires. Checked at gameplay time. |
| `suspension_reason` | `text` | Yes | Human-readable reason. |
| `suspended_by_user_id` | `int → users` | **Yes** | Nullable FK exception. The admin who issued the suspension. |
| `created_at` | `timestamptz` | No | — |
| `updated_at` | `timestamptz` | Yes | — |

---

### `player_stats`

Lifetime per-mode totals. Never reset. One row per `(player_id, game_mode)`. Created lazily on first game completion.

| Column | Type | Notes |
|--------|------|-------|
| `player_id` | `int → players` | Part of unique constraint with `game_mode`. |
| `game_mode` | `smallint` | `0=Pve, 1=Pvp, 2=PvpMultiplayer`. |
| `total_wins / losses / draws` | `int` | Match-level results (not round-level). |
| `games_played` | `int` | Incremented on every game completion. |

---

### `games`

One row per game session (PVE, PVP, or Multiplayer).

| Column | Type | Notes |
|--------|------|-------|
| `game_mode` | `smallint` | `0=Pve, 1=Pvp, 2=PvpMultiplayer`. |
| `total_rounds` | `smallint` | Defaults to `Game:DefaultTotalRounds` (5). |
| `status` | `smallint` | `1=Pending, 2=Active, 3=Completed, 4=Aborted`. |
| `initiator_player_id` | `int → players` | Nullable (PVE has no human initiator concept). |
| `expected_players` | `smallint` | 2–9. Lobby auto-starts when `game_participants` count reaches this. |
| `join_token` | `uuid` | Unique share-link token. NULL for PVE. |
| `lobby_deadline` | `timestamptz` | When the lobby expires. NULL for PVE. |
| `abort_reason` | `smallint` | NULL unless `status=4`. Values: `1=LobbyTimeout, 2=HostLeft, 3=MassDisconnect, 4=Admin, 5=PlayerAbandoned`. |
| `is_draw` | `boolean` | Derived on completion from participant scores. |

**Indexes**: `ix_games_mode_completed`, `ix_games_status`, `ix_games_lobby_deadline (WHERE status=1)`.

---

### `game_participants`

One row per player per game. COMPUTER (player_id=1) always appears in PVE games.

| Column | Type | Notes |
|--------|------|-------|
| `game_id` | `int → games` | Cascade delete. |
| `player_id` | `int → players` | UNIQUE with `game_id`. |
| `seat_number` | `smallint` | 1–9. UNIQUE with `game_id`. |
| `total_score` | `int` | Sum of `points_earned` from `round_moves`. |
| `rounds_won / lost / drawn` | `smallint` | Round-level aggregates. |
| `match_result` | `smallint` | `0=Win, 1=Loss, 2=Draw`. Before completion the code treats the row as `"Pending"` in DTOs even though the DB default is `0`. |
| `is_connected` | `boolean` | SignalR connection state. |
| `left_at` | `timestamptz` | Presence marker set by explicit `POST /v2/games/{guid}/leave`. NULL means present. Non-NULL hides the participant from game-state snapshots but does not release one-active-game eligibility while the game is `Pending` or `Active`. `JoinGameGroup`/rejoin restores presence by setting this back to NULL. |

**Indexes**: `ix_game_participants_player`, `ix_game_participants_player_active (player_id) WHERE left_at IS NULL`. Active-game enforcement must consider non-terminal game status, not `left_at` alone.

---

### `rounds`

One row per round per game.

| Column | Type | Notes |
|--------|------|-------|
| `game_id` | `int → games` | Cascade delete. |
| `round_number` | `smallint` | UNIQUE with `game_id`. 1-based. |
| `state` | `smallint` | `1=WaitingForMoves, 2=Resolving, 3=Resolved`. |
| `deadline_at` | `timestamptz` | `started_at + Game:RoundTimeoutSeconds`. Sweeper aborts rounds past this. |
| `is_draw` | `boolean` | True when all participants scored equally. |

**Index**: `ix_rounds_active_deadline (WHERE state=1)` — used by the sweeper to find expired rounds.

---

### `round_moves`

One row per player per round. Inserted when the player submits a move or when the round timer expires (forfeit row).

| Column | Type | Notes |
|--------|------|-------|
| `round_id` | `int → rounds` | Cascade delete. |
| `player_id` | `int → players` | UNIQUE with `round_id` — enforced by DB constraint; duplicate submissions raise `ConflictException`. |
| `move` | `smallint` | NULL if forfeited (timer expired). Values: `1=Rock, 2=Paper, 3=Scissors, 4=Lizard, 5=Spock`. |
| `points_earned` | `smallint` | `0=Loss/Forfeit, 1=Draw, 2=Win`. |
| `round_result` | `smallint` | `0=Win, 1=Loss, 2=Draw`. |

**Constraint**: `ck_round_moves_no_move_is_loss` — if `move IS NULL` then `points_earned=0` and `round_result=1` (forced loss).

---

### `leaderboard`

Per-player, per-mode leaderboard session. One active row per `(player_id, game_mode)` at any time. A "Clear" admin action flips `is_active=false` for all rows in a mode — the next game a player plays inserts a fresh row. Scoreboard reads do not use this table directly; they read completed `games` and use `leaderboard_resets` as the per-mode cutoff.

| Column | Type | Notes |
|--------|------|-------|
| `player_id` | `int → players` | Partial UNIQUE index with `game_mode WHERE is_active=true`. |
| `game_mode` | `smallint` | — |
| `total_wins / losses / draws` | `int` | Match-level. Accumulate until admin reset. |
| `total_points` | `int` | Sum of all points earned across games in this session. |
| `is_active` | `boolean` | `false` after admin reset. Old rows kept for audit. |

**Indexes**: `uq_leaderboard_active_player_mode (WHERE is_active=true)`, `ix_leaderboard_mode_points`.

---

### `leaderboard_resets`

Audit trail. One row per admin reset action. The latest `reset_at` per `game_mode` is also the scoreboard cutoff: `GET /v2/Leaderboard/{mode}/scoreboard` excludes games completed at or before that timestamp.

| Column | Type | Notes |
|--------|------|-------|
| `game_mode` | `smallint` | Which mode was reset. |
| `reset_by_user_id` | `int → users` | The admin user who triggered the reset. |
| `reason` | `text` | Optional human-readable reason. |
| `reset_at` | `timestamptz` | When the reset occurred. |

---

## 3. Views

### `vw_leaderboard`

Read-only view used by `GET /v2/leaderboard/{mode}/{top}`.

**Definition:**

```sql
SELECT
    l.guid         AS leaderboard_guid,
    p.guid         AS player_guid,
    u.username,
    p.display_name,
    l.game_mode,
    l.total_wins,
    l.total_losses,
    l.total_draws,
    l.total_points,
    l.games_played
FROM   leaderboard l
JOIN   players p ON p.id = l.player_id
JOIN   users   u ON u.id = p.user_id
WHERE  l.is_active   = true
  AND  p.is_inactive = false
  AND  u.is_inactive = false
  AND  u.is_banned   = false
ORDER  BY l.game_mode, l.total_points DESC, l.total_wins DESC;
```

**Filters applied**: active leaderboard session only; neither player nor user is self-deactivated; user is not banned.

**Ordering**: primary by `total_points DESC`, secondary by `total_wins DESC`.

---

### Scoreboard read model

The scoreboard endpoint is a Dapper read model, not a persisted table or database view. The [API Reference](api/API_REFERENCE.md#leaderboard) owns the wire schema; this section owns the storage semantics.

| Aspect | Definition |
|--------|------------|
| Source tables | `games`, `game_participants`, `players`, `users`, `leaderboard_resets` |
| Filter criteria | `games.game_mode = @mode`, `games.status = Completed`, `games.completed_at IS NOT NULL`, and `games.completed_at > MAX(leaderboard_resets.reset_at)` for that mode when a reset exists |
| Ordering and limit | Select games by `games.completed_at DESC, games.id DESC`, limited by caller (`10` for the public endpoint) |
| Participant order | `game_participants.seat_number ASC` within each selected game |
| Reset behavior | The existing leaderboard reset audit row is the cutoff; there is no scoreboard reset table |
| External identifiers | Returns `games.guid` and `players.guid`; internal integer IDs never leave the read model |

| Returned storage field | Source | Purpose |
|------------------------|--------|---------|
| Game GUID, mode, completion time, draw flag | `games` | Match-level row data and winner/draw calculation |
| Player GUID, username, display name | `players` + `users` | Participant identity and display fallback |
| Seat, final score, match result | `game_participants` | Ordered participant result list |

---

## 4. Seed Data

On first PostgreSQL container start, the init script inserts two seed rows:

```sql
INSERT INTO users (id, guid, external_id, username, is_inactive, is_banned)
OVERRIDING SYSTEM VALUE
VALUES (1, '00000000-0000-0000-0000-000000000000', NULL, 'COMPUTER', false, false);

INSERT INTO players (id, guid, user_id, display_name, is_inactive, is_suspended)
OVERRIDING SYSTEM VALUE
VALUES (1, '00000000-0000-0000-0000-000000000001', 1, 'COMPUTER', false, false);

SELECT setval(pg_get_serial_sequence('users',   'id'), (SELECT MAX(id) FROM users));
SELECT setval(pg_get_serial_sequence('players', 'id'), (SELECT MAX(id) FROM players));
```

**Why it exists**: PVE games need a second "player" to hold the computer's moves and scores. All PVE `game_participants` and `round_moves` rows for the computer reference `player_id=1`.

**What breaks if removed**: PVE game creation fails with a FK violation. All existing PVE game data becomes orphaned. The `setval` calls are also required after explicit seed IDs; without them, the first real user/player insert can collide with `id=1`.

---

## 5. Enum Mapping

Persisted enum values are stored as `smallint`; in-memory sentinel values and no-move cases are called out separately.

| C# enum | API wire value | DB value | Notes |
|----------|----------------|----------|-------|
| `GameMode.Pve` | `"Pve"` | `0` | PVE, human vs COMPUTER |
| `GameMode.Pvp` | `"Pvp"` | `1` | Two-player lobby |
| `GameMode.PvpMultiplayer` | `"PvpMultiplayer"` | `2` | 3–9 player lobby |
| `GameStatus.Pending` | `"Pending"` | `1` | Lobby accepting joins |
| `GameStatus.Active` | `"Active"` | `2` | Rounds in progress |
| `GameStatus.Completed` | `"Completed"` | `3` | All rounds resolved |
| `GameStatus.Aborted` | `"Aborted"` | `4` | Terminal abort with `abort_reason` |
| `RoundState.WaitingForMoves` | `"WaitingForMoves"` | `1` | Round accepts moves |
| `RoundState.Resolving` | `"Resolving"` | `2` | Resolution in progress |
| `RoundState.Resolved` | `"Resolved"` | `3` | Scores written |
| `Move.Forfeit` | `"Forfeit"` | *(not stored)* | C# sentinel (`-1`); request validator rejects it |
| `Move.None` | `"None"` | *(not stored)* | C# sentinel (`0`); request validator rejects it |
| `Move.Rock` | `"Rock"` | `1` | Stored in `round_moves.move` |
| `Move.Paper` | `"Paper"` | `2` | Stored in `round_moves.move` |
| `Move.Scissors` | `"Scissors"` | `3` | Stored in `round_moves.move` |
| `Move.Lizard` | `"Lizard"` | `4` | Stored in `round_moves.move` |
| `Move.Spock` | `"Spock"` | `5` | Stored in `round_moves.move` |
| *(no move)* | `null` | `NULL` | For timeout/forfeit rows; constrained to loss + 0 points |
| `RoundResults.Win` | `"Win"` | `0` | Per-player round outcome |
| `RoundResults.Loss` | `"Loss"` | `1` | Per-player round outcome |
| `RoundResults.Draw` | `"Draw"` | `2` | Per-player round outcome |
| `MatchResults.Win` | `"Win"` | `0` | Per-player match outcome |
| `MatchResults.Loss` | `"Loss"` | `1` | Per-player match outcome |
| `MatchResults.Draw` | `"Draw"` | `2` | Per-player match outcome |
| `AbortReason.LobbyTimeout` | `"LobbyTimeout"` | `1` | Stats-impacting default loss |
| `AbortReason.HostLeft` | `"HostLeft"` | `2` | Stat-neutral |
| `AbortReason.MassDisconnect` | `"MassDisconnect"` | `3` | Stats-impacting default loss |
| `AbortReason.Admin` | `"Admin"` | `4` | Stat-neutral |
| `AbortReason.PlayerAbandoned` | `"PlayerAbandoned"` | `5` | Stats-impacting default loss |

---

## 6. Key Indexes

| Index | Table | Columns | Where clause | Purpose |
|-------|-------|---------|--------------|---------|
| `ix_users_external_id` | users | external_id | `IS NOT NULL` | Fast Keycloak sub lookup |
| `ix_games_mode_completed` | games | (game_mode, completed_at DESC) | — | Fast scoreboard reads by mode and completion time |
| `ix_games_status` | games | status | — | Sweeper + active-game checks |
| `ix_games_lobby_deadline` | games | lobby_deadline | `status=1` | Lobby timeout sweeper |
| `ix_game_participants_player_active` | game_participants | player_id | `left_at IS NULL` | Fast active-presence queries; one-active-game enforcement still joins `games` and must not treat `left_at` as release |
| `ix_rounds_active_deadline` | rounds | deadline_at | `state=1` | Round timeout sweeper |
| `uq_leaderboard_active_player_mode` | leaderboard | (player_id, game_mode) | `is_active=true` | One active row per player+mode |
| `ix_leaderboard_mode_points` | leaderboard | (game_mode, total_points DESC) | `is_active=true` | Fast leaderboard reads |
| `ix_leaderboard_resets_mode_at` | leaderboard_resets | (game_mode, reset_at DESC) | — | Reset audit history by mode |
