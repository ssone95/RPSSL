using Npgsql;
using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Core.Entities.Games;
using RPSSL.Core.Enums;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
[DoNotParallelize]
public class GameRepositoryTests : RepositoryIntegrationTestBase
{
    private GameRepository _repo = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _repo = new GameRepository(DbConnection);
        await CleanTablesAsync("game_participants", "games");
    }

    [TestMethod]
    public async Task CreateAsync_InsertsGameRow_WithoutParticipants()
    {
        var entity = new GameEntity
        {
            GameMode = (short)GameMode.Pve,
            TotalRounds = 3,
            Status = (short)GameStatus.Pending,
            ExpectedPlayers = 2,
            JoinToken = Guid.NewGuid(),
            LobbyDeadline = DateTime.UtcNow.AddMinutes(5)
        };

        var game = await _repo.CreateAsync(entity, CancellationToken.None);

        Assert.IsGreaterThan(0, game.Id);
        Assert.AreNotEqual(Guid.Empty, game.Guid);
        Assert.AreEqual(0, await CountParticipantsAsync(game.Id));
    }

    [TestMethod]
    public async Task GetByGuidAsync_ReturnsGame_WhenExists()
    {
        var entity = new GameEntity
        {
            GameMode = (short)GameMode.Pvp,
            TotalRounds = 5,
            Status = (short)GameStatus.Active,
            ExpectedPlayers = 2
        };
        var created = await _repo.CreateAsync(entity, CancellationToken.None);

        var found = await _repo.GetByGuidAsync(created.Guid, CancellationToken.None);

        Assert.IsNotNull(found);
        Assert.AreEqual(created.Id, found.Id);
    }

    [TestMethod]
    public async Task GetByIdAsync_ReturnsGame_WhenExists()
    {
        var entity = new GameEntity
        {
            GameMode = (short)GameMode.Pve,
            TotalRounds = 1,
            Status = (short)GameStatus.Active,
            ExpectedPlayers = 2
        };
        var created = await _repo.CreateAsync(entity, CancellationToken.None);

        var found = await _repo.GetByIdAsync(created.Id, CancellationToken.None);

        Assert.IsNotNull(found);
        Assert.AreEqual(created.Guid, found.Guid);
    }

    private static async Task<int> CountParticipantsAsync(int gameId)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM game_participants WHERE game_id = @gid";
        cmd.Parameters.AddWithValue("gid", gameId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }
}
