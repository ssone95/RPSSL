using System.Data;
using Dapper;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class GameRepository(IDbConnection dbConnection)
    : BaseRepository<GameEntity>(dbConnection), IGameRepository
{
    public Task<GameEntity> CreateAsync(GameEntity entity, CancellationToken cancellationToken)
        => AddAsync(entity, cancellationToken);

    public async Task<GameEntity?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM games
            WHERE id = @Id
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<GameEntity>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<GameEntity?> GetByGuidAsync(Guid guid, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM games
            WHERE guid = @Guid
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<GameEntity>(
            new CommandDefinition(sql, new { Guid = guid }, cancellationToken: cancellationToken));
    }

    public async Task<GameEntity?> GetByJoinTokenAsync(Guid joinToken, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM games
            WHERE join_token = @JoinToken
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<GameEntity>(
            new CommandDefinition(sql, new { JoinToken = joinToken }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<GameEntity>> GetExpiredLobbiesAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM games
            WHERE status = @Pending
              AND lobby_deadline <= @Now;
            """;

        var result = await DbConnection.QueryAsync<GameEntity>(
            new CommandDefinition(sql, new { Pending = (short)GameStatus.Pending, Now = nowUtc }, cancellationToken: cancellationToken));

        return result.AsList();
    }

    public async Task<int> StartAsync(int gameId, DateTime startedAt, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE games SET
                status = @Active,
                started_at = @StartedAt,
                lobby_deadline = NULL,
                join_token = NULL,
                updated_at = now()
            WHERE id = @GameId AND status = @Pending;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, Active = (short)GameStatus.Active, Pending = (short)GameStatus.Pending, StartedAt = startedAt }, cancellationToken: cancellationToken));
    }

    public async Task<int> AbortAsync(int gameId, AbortReason reason, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE games SET
                status = @Aborted,
                abort_reason = @Reason,
                completed_at = now(),
                updated_at = now()
            WHERE id = @GameId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, Aborted = (short)GameStatus.Aborted, Reason = (short)reason }, cancellationToken: cancellationToken));
    }

    public async Task<int> CompleteAsync(int gameId, bool isDraw, DateTime completedAt, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE games SET
                status = @Completed,
                is_draw = @IsDraw,
                completed_at = @CompletedAt,
                updated_at = now()
            WHERE id = @GameId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, Completed = (short)GameStatus.Completed, IsDraw = isDraw, CompletedAt = completedAt }, cancellationToken: cancellationToken));
    }

    public override async Task<GameEntity> AddAsync(GameEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO games (guid, game_mode, total_rounds, status, is_draw, initiator_player_id, expected_players, join_token, lobby_deadline, started_at, completed_at, abort_reason, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameMode, @TotalRounds, @Status, @IsDraw, @InitiatorPlayerId, @ExpectedPlayers, @JoinToken, @LobbyDeadline, @StartedAt, @CompletedAt, @AbortReason, now(), now())
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<GameEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<GameEntity> UpdateAsync(GameEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE games SET
                status = @Status,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<GameEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<PlayerEntity>> GetPlayersForGameAsync(int gameId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT p.* FROM players p
            INNER JOIN game_participants gp ON gp.player_id = p.id
            WHERE gp.game_id = @GameId
            ORDER BY gp.seat_number;
            """;

        var result = await DbConnection.QueryAsync<PlayerEntity>(
            new CommandDefinition(sql, new { GameId = gameId }, cancellationToken: cancellationToken));

        return result.AsList();
    }
}
