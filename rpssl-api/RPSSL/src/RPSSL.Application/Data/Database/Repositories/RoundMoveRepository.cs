using System.Data;
using Dapper;
using Npgsql;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class RoundMoveRepository(IDbConnection dbConnection)
    : BaseRepository<RoundMoveEntity>(dbConnection), IRoundMoveRepository
{
    public async Task<RoundMoveEntity> SubmitAsync(int roundId, int playerId, Move move, DateTime submittedAt, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO round_moves (guid, round_id, player_id, move, points_earned, round_result, submitted_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @RoundId, @PlayerId, @Move, 0, @Loss, @SubmittedAt, now(), now())
            RETURNING *;
            """;

        try
        {
            return await DbConnection.QuerySingleAsync<RoundMoveEntity>(
                new CommandDefinition(sql, new { RoundId = roundId, PlayerId = playerId, Move = (short)move, Loss = (short)RoundResults.Loss, SubmittedAt = submittedAt }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw PostgresErrorMapper.Map(ex, "move_already_submitted");
        }
    }

    public async Task<RoundMoveEntity> RecordNoMoveAsync(int roundId, int playerId, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO round_moves (guid, round_id, player_id, move, points_earned, round_result, submitted_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @RoundId, @PlayerId, NULL, 0, @Loss, NULL, now(), now())
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<RoundMoveEntity>(
            new CommandDefinition(sql, new { RoundId = roundId, PlayerId = playerId, Loss = (short)RoundResults.Loss }, cancellationToken: cancellationToken));
    }

    public async Task<int> ScoreMoveAsync(int roundMoveId, short pointsEarned, RoundResults result, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE round_moves SET
                points_earned = @PointsEarned,
                round_result = @RoundResult,
                updated_at = now()
            WHERE id = @RoundMoveId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { RoundMoveId = roundMoveId, PointsEarned = pointsEarned, RoundResult = (short)result }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<RoundMoveEntity>> GetForRoundAsync(int roundId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM round_moves
            WHERE round_id = @RoundId;
            """;

        var result = await DbConnection.QueryAsync<RoundMoveEntity>(
            new CommandDefinition(sql, new { RoundId = roundId }, cancellationToken: cancellationToken));

        return result.AsList();
    }

    public override async Task<RoundMoveEntity> AddAsync(RoundMoveEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO round_moves (guid, round_id, player_id, move, points_earned, round_result, submitted_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @RoundId, @PlayerId, @Move, @PointsEarned, @RoundResult, @SubmittedAt, now(), now())
            RETURNING *;
            """;

        entity.CreatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<RoundMoveEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<RoundMoveEntity> UpdateAsync(RoundMoveEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE round_moves SET
                points_earned = @PointsEarned,
                round_result = @RoundResult,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<RoundMoveEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
