using System.Data;
using Dapper;
using Npgsql;
using RPSSL.Core.Entities.Players;
using RPSSL.Infrastructure.Abstractions.Players;

namespace RPSSL.Application.Data.Database.Repositories;

public class PlayerRepository(IDbConnection dbConnection)
    : BaseRepository<PlayerEntity>(dbConnection), IPlayerRepository
{
    public async Task<PlayerEntity?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM players
            WHERE id = @Id
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<PlayerEntity>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<PlayerEntity?> GetByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM players
            WHERE user_id = @UserId AND is_inactive = false
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<PlayerEntity>(
            new CommandDefinition(sql, new { UserId = userId }, cancellationToken: cancellationToken));
    }

    public async Task<PlayerEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM players
            WHERE guid = @Guid AND is_inactive = false
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<PlayerEntity>(
            new CommandDefinition(sql, new { Guid = guid }, cancellationToken: cancellationToken));
    }

    public async Task<PlayerEntity> CreateForUserAsync(int userId, string? displayName, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO players (guid, user_id, display_name, is_suspended, created_at, updated_at, is_inactive)
            VALUES (gen_random_uuid(), @UserId, @DisplayName, false, now(), now(), false)
            RETURNING *;
            """;

        try
        {
            return await DbConnection.QuerySingleAsync<PlayerEntity>(
                new CommandDefinition(sql, new { UserId = userId, DisplayName = displayName }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw PostgresErrorMapper.Map(ex, "player_profile_exists");
        }
    }

    public async Task<PlayerEntity> UpdateDisplayNameAsync(int id, string displayName, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE players SET
                display_name = @DisplayName,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<PlayerEntity>(
            new CommandDefinition(sql, new { Id = id, DisplayName = displayName }, cancellationToken: cancellationToken));
    }

    public async Task<PlayerEntity> SetSuspensionAsync(int id, bool suspended, DateTime? until, string? reason, int? bySuperUserId, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE players SET
                is_suspended = @Suspended,
                suspended_until = @Until,
                suspension_reason = @Reason,
                suspended_by_user_id = @BySuperUserId,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<PlayerEntity>(
            new CommandDefinition(sql, new { Id = id, Suspended = suspended, Until = until, Reason = reason, BySuperUserId = bySuperUserId }, cancellationToken: cancellationToken));
    }

    public async Task<PlayerEntity> SetInactiveAsync(int id, bool inactive, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE players SET
                is_inactive = @Inactive,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<PlayerEntity>(
            new CommandDefinition(sql, new { Id = id, Inactive = inactive }, cancellationToken: cancellationToken));
    }

    public override async Task<PlayerEntity> AddAsync(PlayerEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO players (guid, user_id, display_name, is_suspended, created_at, updated_at, is_inactive)
            VALUES (gen_random_uuid(), @UserId, @DisplayName, @IsSuspended, @CreatedAt, @UpdatedAt, false)
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<PlayerEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<PlayerEntity> UpdateAsync(PlayerEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE players SET
                display_name = @DisplayName,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<PlayerEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
