using System.Data;
using Dapper;
using RPSSL.Core.Entities.Leaderboard;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class LeaderboardResetRepository(IDbConnection dbConnection)
    : BaseRepository<LeaderboardResetEntity>(dbConnection), ILeaderboardResetRepository
{
    public async Task<LeaderboardResetEntity> CreateAsync(GameMode mode, int byUserId, string? reason, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO leaderboard_resets (guid, game_mode, reset_by_user_id, reason, reset_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameMode, @ByUserId, @Reason, now(), now(), now())
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<LeaderboardResetEntity>(
            new CommandDefinition(sql, new { GameMode = (short)mode, ByUserId = byUserId, Reason = reason }, cancellationToken: cancellationToken));
    }

    public override async Task<LeaderboardResetEntity> AddAsync(LeaderboardResetEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO leaderboard_resets (guid, game_mode, reset_by_user_id, reason, reset_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameMode, @ResetByUserId, @Reason, @ResetAt, now(), now())
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<LeaderboardResetEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<LeaderboardResetEntity> UpdateAsync(LeaderboardResetEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE leaderboard_resets SET
                reason = @Reason,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<LeaderboardResetEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
