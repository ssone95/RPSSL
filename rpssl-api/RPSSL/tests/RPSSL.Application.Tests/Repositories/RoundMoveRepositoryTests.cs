using Npgsql;
using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Core.Enums;
using RPSSL.Core.Exceptions;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
[DoNotParallelize]
public class RoundMoveRepositoryTests : RepositoryIntegrationTestBase
{
    private RoundMoveRepository _repo = null!;
    private int _playerId;
    private int _roundId;

    [TestInitialize]
    public async Task Setup()
    {
        _repo = new RoundMoveRepository(DbConnection);
        await CleanTablesAsync("round_moves", "rounds", "game_participants", "games", "players", "users");
        (_playerId, _roundId) = await SeedPlayerAndRoundAsync();
    }

    [TestMethod]
    public async Task SubmitAsync_FirstCall_Succeeds()
    {
        var move = await _repo.SubmitAsync(_roundId, _playerId, Move.Rock, DateTime.UtcNow, CancellationToken.None);

        Assert.IsGreaterThan(0, move.Id);
        Assert.AreEqual((short)Move.Rock, move.Move);
    }

    [TestMethod]
    public async Task SubmitAsync_SecondCall_ThrowsConflictException_WithExpectedCode()
    {
        await _repo.SubmitAsync(_roundId, _playerId, Move.Rock, DateTime.UtcNow, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _repo.SubmitAsync(_roundId, _playerId, Move.Scissors, DateTime.UtcNow, CancellationToken.None));

        Assert.AreEqual("move_already_submitted", ex.Code);
    }

    private static async Task<(int playerId, int roundId)> SeedPlayerAndRoundAsync()
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            WITH u AS (
                INSERT INTO users (username) VALUES ('mover') RETURNING id
            ),
            p AS (
                INSERT INTO players (user_id, guid) SELECT id, gen_random_uuid() FROM u RETURNING id
            ),
            g AS (
                INSERT INTO games (game_mode, total_rounds, status, expected_players, created_at, updated_at)
                VALUES (1, 3, 2, 2, now(), now())
                RETURNING id
            ),
            gp AS (
                INSERT INTO game_participants (game_id, player_id, seat_number, joined_at, created_at, updated_at)
                SELECT g.id, p.id, 1, now(), now(), now() FROM g, p RETURNING player_id
            ),
            r AS (
                INSERT INTO rounds (game_id, round_number, state, started_at, deadline_at, played_at, created_at, updated_at)
                SELECT g.id, 1, 1, now(), now() + interval '1 minute', now(), now(), now() FROM g
                RETURNING id
            )
            SELECT gp.player_id, r.id FROM gp, r;
            """;

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt32(0), reader.GetInt32(1));
    }
}
