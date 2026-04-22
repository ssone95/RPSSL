using System.Data;
using Dapper;
using Npgsql;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Data.Database.Repositories;

public class GameParticipantRepository(IDbConnection dbConnection)
    : BaseRepository<GameParticipantEntity>(dbConnection), IGameParticipantRepository
{
    public async Task<GameParticipantEntity> AddAsync(int gameId, int playerId, short seat, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO game_participants (guid, game_id, player_id, seat_number, total_score, rounds_won, rounds_lost, rounds_drawn, match_result, is_connected, joined_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameId, @PlayerId, @Seat, 0, 0, 0, 0, 0, true, now(), now(), now())
            RETURNING *;
            """;

        try
        {
            return await DbConnection.QuerySingleAsync<GameParticipantEntity>(
                new CommandDefinition(sql, new { GameId = gameId, PlayerId = playerId, Seat = seat }, cancellationToken: cancellationToken));
        }
        catch (PostgresException ex)
        {
            throw PostgresErrorMapper.Map(ex, "seat_taken_or_already_joined");
        }
    }

    public async Task<GameEntity?> GetActiveGameForPlayerAsync(int playerId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT g.* FROM game_participants gp
            INNER JOIN games g ON g.id = gp.game_id
            WHERE gp.player_id = @PlayerId
              AND g.status IN (@Pending, @Active)
            LIMIT 1;
            """;

        return await DbConnection.QuerySingleOrDefaultAsync<GameEntity>(
            new CommandDefinition(sql, new { PlayerId = playerId, Pending = (short)GameStatus.Pending, Active = (short)GameStatus.Active }, cancellationToken: cancellationToken));
    }

    public async Task<int> MarkLeftAsync(int gameId, int playerId, DateTime leftAt, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE game_participants SET
                left_at = @LeftAt,
                is_connected = false,
                disconnected_at = @LeftAt,
                updated_at = now()
            WHERE game_id = @GameId AND player_id = @PlayerId AND left_at IS NULL;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, PlayerId = playerId, LeftAt = leftAt }, cancellationToken: cancellationToken));
    }

    public async Task<int> RestorePresenceAsync(int gameId, int playerId, DateTime atUtc, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE game_participants SET
                left_at = NULL,
                is_connected = true,
                disconnected_at = NULL,
                updated_at = now()
            WHERE game_id = @GameId AND player_id = @PlayerId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, PlayerId = playerId, AtUtc = atUtc }, cancellationToken: cancellationToken));
    }

    public async Task<int> SetConnectionAsync(int gameId, int playerId, bool connected, DateTime atUtc, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE game_participants SET
                is_connected = @Connected,
                disconnected_at = CASE WHEN @Connected THEN NULL ELSE @AtUtc END,
                updated_at = now()
            WHERE game_id = @GameId AND player_id = @PlayerId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { GameId = gameId, PlayerId = playerId, Connected = connected, AtUtc = atUtc }, cancellationToken: cancellationToken));
    }

    public async Task<int> UpdateAggregatesAsync(int participantId, int totalScore, short roundsWon, short roundsLost, short roundsDrawn, MatchResults result, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE game_participants SET
                total_score = @TotalScore,
                rounds_won = @RoundsWon,
                rounds_lost = @RoundsLost,
                rounds_drawn = @RoundsDrawn,
                match_result = @MatchResult,
                updated_at = now()
            WHERE id = @ParticipantId;
            """;

        return await DbConnection.ExecuteAsync(
            new CommandDefinition(sql, new { ParticipantId = participantId, TotalScore = totalScore, RoundsWon = roundsWon, RoundsLost = roundsLost, RoundsDrawn = roundsDrawn, MatchResult = (short)result }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<GameParticipantEntity>> GetForGameAsync(int gameId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT * FROM game_participants
            WHERE game_id = @GameId
            ORDER BY seat_number;
            """;

        var result = await DbConnection.QueryAsync<GameParticipantEntity>(
            new CommandDefinition(sql, new { GameId = gameId }, cancellationToken: cancellationToken));

        return result.AsList();
    }

    public override async Task<GameParticipantEntity> AddAsync(GameParticipantEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO game_participants (guid, game_id, player_id, seat_number, total_score, rounds_won, rounds_lost, rounds_drawn, match_result, is_connected, joined_at, created_at, updated_at)
            VALUES (gen_random_uuid(), @GameId, @PlayerId, @SeatNumber, @TotalScore, @RoundsWon, @RoundsLost, @RoundsDrawn, @MatchResult, @IsConnected, @JoinedAt, now(), now())
            RETURNING *;
            """;

        return await DbConnection.QuerySingleAsync<GameParticipantEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }

    public override async Task<GameParticipantEntity> UpdateAsync(GameParticipantEntity entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE game_participants SET
                total_score = @TotalScore,
                rounds_won = @RoundsWon,
                rounds_lost = @RoundsLost,
                rounds_drawn = @RoundsDrawn,
                match_result = @MatchResult,
                updated_at = now()
            WHERE id = @Id
            RETURNING *;
            """;

        entity.UpdatedAt = DateTime.UtcNow;

        return await DbConnection.QuerySingleAsync<GameParticipantEntity>(
            new CommandDefinition(sql, entity, cancellationToken: cancellationToken));
    }
}
