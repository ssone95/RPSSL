using Npgsql;
using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Core.Enums;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
[DoNotParallelize]
public class GameParticipantRepositoryTests : RepositoryIntegrationTestBase
{
    private GameParticipantRepository _repo = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _repo = new GameParticipantRepository(DbConnection);
        await CleanTablesAsync("game_participants", "games", "players", "users");
    }

    [TestMethod]
    public async Task GetActiveGameForPlayerAsync_LeftPendingGame_ReturnsGame()
    {
        var (gameId, playerId) = await SeedGameParticipantAsync(GameStatus.Pending);
        await _repo.MarkLeftAsync(gameId, playerId, DateTime.UtcNow, CancellationToken.None);

        var activeGame = await _repo.GetActiveGameForPlayerAsync(playerId, CancellationToken.None);

        Assert.IsNotNull(activeGame);
        Assert.AreEqual(gameId, activeGame.Id);
    }

    [TestMethod]
    public async Task GetActiveGameForPlayerAsync_LeftCompletedGame_ReturnsNull()
    {
        var (gameId, playerId) = await SeedGameParticipantAsync(GameStatus.Completed);
        await _repo.MarkLeftAsync(gameId, playerId, DateTime.UtcNow, CancellationToken.None);

        var activeGame = await _repo.GetActiveGameForPlayerAsync(playerId, CancellationToken.None);

        Assert.IsNull(activeGame);
    }

    [TestMethod]
    public async Task MarkLeftAsync_SetsLeftAndDisconnectedPresence()
    {
        var (gameId, playerId) = await SeedGameParticipantAsync(GameStatus.Active);
        var leftAt = DateTime.UtcNow;

        await _repo.MarkLeftAsync(gameId, playerId, leftAt, CancellationToken.None);

        var participant = (await _repo.GetForGameAsync(gameId, CancellationToken.None)).Single();
        Assert.IsFalse(participant.IsConnected);
        Assert.IsNotNull(participant.LeftAt);
        Assert.IsNotNull(participant.DisconnectedAt);
    }

    [TestMethod]
    public async Task RestorePresenceAsync_ClearsLeftAndDisconnectState()
    {
        var (gameId, playerId) = await SeedGameParticipantAsync(GameStatus.Active);
        await _repo.MarkLeftAsync(gameId, playerId, DateTime.UtcNow, CancellationToken.None);

        await _repo.RestorePresenceAsync(gameId, playerId, DateTime.UtcNow, CancellationToken.None);

        var participant = (await _repo.GetForGameAsync(gameId, CancellationToken.None)).Single();
        Assert.IsTrue(participant.IsConnected);
        Assert.IsNull(participant.LeftAt);
        Assert.IsNull(participant.DisconnectedAt);
    }

    private static async Task<(int gameId, int playerId)> SeedGameParticipantAsync(GameStatus status)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            WITH u AS (
                INSERT INTO users (username) VALUES (@Username) RETURNING id
            ),
            p AS (
                INSERT INTO players (user_id, guid) SELECT id, gen_random_uuid() FROM u RETURNING id
            ),
            g AS (
                INSERT INTO games (game_mode, total_rounds, status, expected_players, created_at, updated_at)
                VALUES (2, 5, @Status, 2, now(), now())
                RETURNING id
            ),
            gp AS (
                INSERT INTO game_participants (game_id, player_id, seat_number, is_connected, joined_at, created_at, updated_at)
                SELECT g.id, p.id, 1, true, now(), now(), now() FROM g, p RETURNING game_id, player_id
            )
            SELECT game_id, player_id FROM gp;
            """;
        cmd.Parameters.AddWithValue("Username", $"participant-{Guid.NewGuid()}");
        cmd.Parameters.AddWithValue("Status", (short)status);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt32(0), reader.GetInt32(1));
    }
}
