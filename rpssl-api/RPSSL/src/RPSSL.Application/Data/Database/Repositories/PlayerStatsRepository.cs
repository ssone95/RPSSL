using System.Data;
using Dapper;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Players;

namespace RPSSL.Application.Data.Database.Repositories;

public class PlayerStatsRepository(IDbConnection dbConnection)
    : BaseRepository<PlayerStatsEntity>(dbConnection), IPlayerStatsRepository
{
    public async Task<PlayerStatsEntity> UpsertAfterGameAsync(int playerId, GameMode mode, MatchResults result, CancellationToken cancellationToken)
    {
        var (dw, dl, dd) = result switch
        {
            MatchResults.Win => (1, 0, 0),
            MatchResults.Loss => (0, 1, 0),
            MatchResults.Draw => (0, 0, 1),
            _ => (0, 0, 0)
        };

        const string sql = """
            INSERT INTO player_stats (guid, player_id, game_mode, total_wins, total_losses, total_draws, games_played, created_at, updated_at)
            VALUES (gen_random_uuid(), @PlayerId, @GameMode, @Dw, @Dl, @Dd, 1, now(), now())
            ON CONFLICT (player_id, game_mode) DO UPDATE SET
                total_wins = player_stats.total_wins + @Dw,
                total_losses = player_stats.total_losses + @Dl,
                total_draws = player_stats.total_draws + @Dd,
                games_played = player_stats.games_played + 1,
                updated_at = now()
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<PlayerStatsEntity>(
            new CommandDefinition(sql, new { PlayerId = playerId, GameMode = (short)mode, Dw = dw, Dl = dl, Dd = dd }, cancellationToken: cancellationToken));
    }

    public override async Task<PlayerStatsEntity> AddAsync(PlayerStatsEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO player_stats (guid, player_id, game_mode, total_wins, total_losses, total_draws, games_played, created_at, updated_at)
            VALUES (gen_random_uuid(), @PlayerId, @GameMode, @TotalWins, @TotalLosses, @TotalDraws, @GamesPlayed, @CreatedAt, @UpdatedAt)
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<PlayerStatsEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<PlayerStatsEntity> UpdateAsync(PlayerStatsEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE player_stats SET
                total_wins = @TotalWins,
                total_losses = @TotalLosses,
                total_draws = @TotalDraws,
                games_played = @GamesPlayed,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<PlayerStatsEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
