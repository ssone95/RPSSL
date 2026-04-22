using System.Data;
using Dapper;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class RoundRepository(IDbConnection dbConnection)
    : BaseRepository<RoundEntity>(dbConnection), IRoundRepository
{
    public async Task<RoundEntity> CreateAsync(int gameId, short roundNumber, DateTime startedAt, DateTime deadlineAt, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO rounds (guid, game_id, round_number, state, is_draw, started_at, deadline_at, resolved_at, played_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameId, @RoundNumber, @State, false, @StartedAt, @DeadlineAt, NULL, @StartedAt, now(), now())
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<RoundEntity>(
            new CommandDefinition(sql, new { GameId = gameId, RoundNumber = roundNumber, State = (short)RoundState.WaitingForMoves, StartedAt = startedAt, DeadlineAt = deadlineAt }, cancellationToken: cancellationToken));
    }

    public async Task<RoundEntity?> GetCurrentAsync(int gameId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM rounds
            WHERE game_id = @GameId
            ORDER BY round_number DESC
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<RoundEntity>(
            new CommandDefinition(sql, new { GameId = gameId }, cancellationToken: cancellationToken));
    }

    public async Task<RoundEntity?> GetByIdAsync(int roundId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM rounds
            WHERE id = @RoundId
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<RoundEntity>(
            new CommandDefinition(sql, new { RoundId = roundId }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<RoundEntity>> GetExpiredActiveRoundsAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM rounds
            WHERE state = @WaitingForMoves
              AND deadline_at <= @Now;
            """;

        var result = await DbConnection.QueryAsync<RoundEntity>(
            new CommandDefinition(sql, new { WaitingForMoves = (short)RoundState.WaitingForMoves, Now = nowUtc }, cancellationToken: cancellationToken));

        return result.AsList();
    }

    public async Task<int> SetStateAsync(int roundId, RoundState newState, DateTime? resolvedAt, bool isDraw, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE rounds SET
                state = @NewState,
                resolved_at = @ResolvedAt,
                is_draw = @IsDraw,
                updated_at = now()
            WHERE id = @RoundId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { RoundId = roundId, NewState = (short)newState, ResolvedAt = resolvedAt, IsDraw = isDraw }, cancellationToken: cancellationToken));
    }

    public override async Task<RoundEntity> AddAsync(RoundEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO rounds (guid, game_id, round_number, state, is_draw, started_at, deadline_at, resolved_at, played_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameId, @RoundNumber, @State, @IsDraw, @StartedAt, @DeadlineAt, @ResolvedAt, @PlayedAt, now(), now())
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<RoundEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<RoundEntity> UpdateAsync(RoundEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE rounds SET
                state = @State,
                is_draw = @IsDraw,
                resolved_at = @ResolvedAt,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<RoundEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
