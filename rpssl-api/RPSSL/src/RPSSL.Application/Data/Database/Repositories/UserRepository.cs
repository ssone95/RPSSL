using System.Data;
using Dapper;
using RPSSL.Core.Entities.Users;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Data.Database.Repositories;

public class UserRepository(IDbConnection dbConnection)
    : BaseRepository<UserEntity>(dbConnection), IUserRepository
{
    public async Task<UserEntity?> GetByExternalIdAsync(Guid externalId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM users
            WHERE external_id = @ExternalId AND is_inactive = false
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<UserEntity>(
            new CommandDefinition(sql, new { ExternalId = externalId }, cancellationToken: cancellationToken));
    }

    public async Task<UserEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM users
            WHERE guid = @Guid AND is_inactive = false
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<UserEntity>(
            new CommandDefinition(sql, new { Guid = guid }, cancellationToken: cancellationToken));
    }

    public async Task<UserEntity> UpsertAsync(UserEntity entity, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO users (guid, external_id, username, email, is_banned, ban_reason, banned_at, banned_by_user_id, created_at, updated_at, is_inactive)
            VALUES (@Guid, @ExternalId, @Username, @Email, @IsBanned, @BanReason, @BannedAt, @BannedByUserId, @CreatedAt, @UpdatedAt, false)
            ON CONFLICT (external_id) DO UPDATE SET
                username = EXCLUDED.username,
                email = EXCLUDED.email,
                updated_at = now()
            RETURNING *;
            """;

        entity.Guid = entity.Guid == Guid.Empty ? Guid.NewGuid() : entity.Guid;
        entity.CreatedAt = entity.CreatedAt == default ? DateTime.UtcNow : entity.CreatedAt;
        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<UserEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public async Task<UserEntity> SetBanAsync(int id, bool banned, string? reason, int? bannedByUserId, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE users SET
                is_banned = @Banned,
                ban_reason = @Reason,
                banned_at = CASE WHEN @Banned THEN now() ELSE NULL END,
                banned_by_user_id = @BannedByUserId,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<UserEntity>(
            new CommandDefinition(sql, new { Id = id, Banned = banned, Reason = reason, BannedByUserId = bannedByUserId }, cancellationToken: cancellationToken));
    }

    public async Task<UserEntity> SetInactiveAsync(int id, bool inactive, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE users SET
                is_inactive = @Inactive,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<UserEntity>(
            new CommandDefinition(sql, new { Id = id, Inactive = inactive }, cancellationToken: cancellationToken));
    }

    public override async Task<UserEntity> AddAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO users (guid, external_id, username, email, is_banned, ban_reason, banned_at, banned_by_user_id, created_at, updated_at, is_inactive)
            VALUES (@Guid, @ExternalId, @Username, @Email, @IsBanned, @BanReason, @BannedAt, @BannedByUserId, @CreatedAt, @UpdatedAt, false)
            RETURNING *;
            """;

        entity.Guid = Guid.NewGuid();
        entity.CreatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<UserEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<UserEntity> UpdateAsync(UserEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE users SET
                username = @Username,
                email = @Email,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<UserEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
