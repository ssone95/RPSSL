using System.Data;
using Dapper;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Leaderboard;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class LeaderboardRepository(IDbConnection dbConnection)
    : BaseRepository<LeaderboardEntity>(dbConnection), ILeaderboardRepository
{
    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetTopAsync(GameMode mode, int top, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM vw_leaderboard
            WHERE game_mode = @Mode
            ORDER BY total_points DESC, total_wins DESC
            LIMIT @Top;
            """;

        var result = await DbConnection.QueryAsync<LeaderboardEntryDto>(
            new CommandDefinition(sql, new { Mode = (short)mode, Top = top }, cancellationToken: cancellationToken));

        return result.AsList();
    }

    public async Task<IReadOnlyList<ScoreboardMatchDto>> GetScoreboardAsync(GameMode mode, int top, CancellationToken cancellationToken)
    {
        top = Math.Clamp(top, 1, 100);

        const string sql = """
            WITH latest_reset AS (
                SELECT MAX(reset_at) AS reset_at
                FROM leaderboard_resets
                WHERE game_mode = @Mode
            ),
            selected_games AS (
                SELECT g.id, g.guid AS game_guid, g.game_mode, g.completed_at, g.is_draw
                FROM games g
                CROSS JOIN latest_reset lr
                WHERE g.game_mode = @Mode
                  AND g.status = @Completed
                  AND g.completed_at IS NOT NULL
                  AND (lr.reset_at IS NULL OR g.completed_at > lr.reset_at)
                ORDER BY g.completed_at DESC, g.id DESC
                LIMIT @Top
            )
            SELECT
                sg.game_guid,
                sg.game_mode,
                sg.completed_at,
                sg.is_draw,
                p.guid AS player_guid,
                u.username,
                p.display_name,
                gp.seat_number,
                gp.total_score AS final_score,
                gp.match_result
            FROM selected_games sg
            INNER JOIN game_participants gp ON gp.game_id = sg.id
            INNER JOIN players p ON p.id = gp.player_id
            INNER JOIN users u ON u.id = p.user_id
            ORDER BY sg.completed_at DESC, sg.id DESC, gp.seat_number;
            """;

        var rows = await DbConnection.QueryAsync<ScoreboardRow>(
            new CommandDefinition(sql, new { Mode = (short)mode, Completed = (short)GameStatus.Completed, Top = top }, cancellationToken: cancellationToken));

        return rows
            .GroupBy(row => row.GameGuid)
            .Select(group =>
            {
                var first = group.First();
                var participants = group
                    .OrderBy(row => row.SeatNumber)
                    .Select(row => new ScoreboardParticipantDto(
                        row.PlayerGuid,
                        row.Username,
                        row.DisplayName,
                        row.SeatNumber,
                        row.FinalScore,
                        ((MatchResults)row.MatchResult).ToString()))
                    .ToList();
                var winner = participants.FirstOrDefault(participant => participant.Result == MatchResults.Win.ToString());

                return new ScoreboardMatchDto(
                    first.GameGuid,
                    (GameMode)first.GameMode,
                    first.CompletedAt!.Value,
                    first.IsDraw ? MatchResults.Draw.ToString() : MatchResults.Win.ToString(),
                    first.IsDraw ? null : winner?.PlayerGuid,
                    participants);
            })
            .ToList();
    }

    public async Task<int> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, int pointsDelta, CancellationToken cancellationToken)
    {
        var (dw, dl, dd) = result switch
        {
            MatchResults.Win => (1, 0, 0),
            MatchResults.Loss => (0, 1, 0),
            MatchResults.Draw => (0, 0, 1),
            _ => (0, 0, 0)
        };

        const string sql = """
            INSERT INTO leaderboard (guid, player_id, game_mode, total_wins, total_losses, total_draws, total_points, games_played, is_active, created_at, updated_at)
            VALUES (gen_random_uuid(), @PlayerId, @GameMode, @Dw, @Dl, @Dd, @PointsDelta, 1, true, now(), now())
            ON CONFLICT (player_id, game_mode) WHERE is_active DO UPDATE SET
                total_wins = leaderboard.total_wins + @Dw,
                total_losses = leaderboard.total_losses + @Dl,
                total_draws = leaderboard.total_draws + @Dd,
                total_points = leaderboard.total_points + @PointsDelta,
                games_played = leaderboard.games_played + 1,
                updated_at = now();
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { PlayerId = playerId, GameMode = (short)mode, Dw = dw, Dl = dl, Dd = dd, PointsDelta = pointsDelta }, cancellationToken: cancellationToken));
    }

    public async Task<int> ResetModeAsync(GameMode mode, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE leaderboard SET
                is_active = false,
                updated_at = now()
            WHERE game_mode = @Mode AND is_active = true;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { Mode = (short)mode }, cancellationToken: cancellationToken));
    }

    public override async Task<LeaderboardEntity> AddAsync(LeaderboardEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO leaderboard (guid, player_id, game_mode, total_wins, total_losses, total_draws, total_points, games_played, is_active, created_at, updated_at)
            VALUES (gen_random_uuid(), @PlayerId, @GameMode, @TotalWins, @TotalLosses, @TotalDraws, @TotalPoints, @GamesPlayed, @IsActive, now(), now())
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<LeaderboardEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<LeaderboardEntity> UpdateAsync(LeaderboardEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE leaderboard SET
                total_wins = @TotalWins,
                total_losses = @TotalLosses,
                total_draws = @TotalDraws,
                total_points = @TotalPoints,
                games_played = @GamesPlayed,
                is_active = @IsActive,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<LeaderboardEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    private sealed class ScoreboardRow
    {
        public Guid GameGuid { get; init; }
        public short GameMode { get; init; }
        public DateTime? CompletedAt { get; init; }
        public bool IsDraw { get; init; }
        public Guid PlayerGuid { get; init; }
        public string Username { get; init; } = string.Empty;
        public string? DisplayName { get; init; }
        public short SeatNumber { get; init; }
        public int FinalScore { get; init; }
        public short MatchResult { get; init; }
    }
}
