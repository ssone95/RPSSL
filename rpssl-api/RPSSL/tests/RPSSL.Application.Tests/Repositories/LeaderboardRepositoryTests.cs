using Npgsql;
using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
[DoNotParallelize]
public class LeaderboardRepositoryTests : RepositoryIntegrationTestBase
{
    private LeaderboardRepository _repo = null!;
    private int _playerId;

    [TestInitialize]
    public async Task Setup()
    {
        _repo = new LeaderboardRepository(DbConnection);
        await CleanTablesAsync("leaderboard_resets", "leaderboard", "game_participants", "games", "players", "users");
        _playerId = (await SeedPlayerAsync()).PlayerId;
    }

    [TestMethod]
    public async Task UpsertAfterGameAsync_FirstCall_CreatesActiveRow()
    {
        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Win, 3, CancellationToken.None);

        var row = await ReadLeaderboardRowAsync(_playerId, GameMode.Pve);
        Assert.IsNotNull(row);
        Assert.AreEqual(1, row.TotalWins);
        Assert.AreEqual(3, row.TotalPoints);
        Assert.IsTrue(row.IsActive);
    }

    [TestMethod]
    public async Task UpsertAfterGameAsync_IncremenetsActiveRow_LeavesInactiveRowUntouched()
    {
        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Win, 3, CancellationToken.None);

        await DeactivateLeaderboardRowAsync(_playerId, GameMode.Pve);

        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Win, 5, CancellationToken.None);

        var rows = await ReadAllLeaderboardRowsAsync(_playerId, GameMode.Pve);
        Assert.HasCount(2, rows, "a new active row should have been inserted");

        var activeRow = rows.Single(r => r.IsActive);
        Assert.AreEqual(1, activeRow.TotalWins);
        Assert.AreEqual(5, activeRow.TotalPoints);

        var inactiveRow = rows.Single(r => !r.IsActive);
        Assert.AreEqual(1, inactiveRow.TotalWins);
        Assert.AreEqual(3, inactiveRow.TotalPoints);
    }

    [TestMethod]
    public async Task UpsertAfterGameAsync_SecondCallOnActiveRow_AccumulatesStats()
    {
        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Win, 3, CancellationToken.None);
        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Loss, 0, CancellationToken.None);

        var row = await ReadLeaderboardRowAsync(_playerId, GameMode.Pve);
        Assert.IsNotNull(row);
        Assert.AreEqual(1, row.TotalWins);
        Assert.AreEqual(1, row.TotalLosses);
        Assert.AreEqual(2, row.GamesPlayed);
        Assert.AreEqual(3, row.TotalPoints);
    }

    [TestMethod]
    public async Task ResetModeAsync_SetsIsActiveFalse_ForMatchingRows()
    {
        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pve, MatchResults.Win, 3, CancellationToken.None);

        await _repo.ResetModeAsync(GameMode.Pve, CancellationToken.None);

        var row = await ReadLeaderboardRowAsync(_playerId, GameMode.Pve);
        Assert.IsNull(row, "active row should no longer exist after reset");
    }

    [TestMethod]
    public async Task GetTopAsync_ReturnsRowsOrderedByPointsDescending()
    {
        var playerId2 = (await SeedPlayerAsync("lb_player2")).PlayerId;
        var playerId3 = (await SeedPlayerAsync("lb_player3")).PlayerId;

        await _repo.UpsertAfterGameAsync(_playerId, GameMode.Pvp, MatchResults.Win, 10, CancellationToken.None);
        await _repo.UpsertAfterGameAsync(playerId2, GameMode.Pvp, MatchResults.Win, 30, CancellationToken.None);
        await _repo.UpsertAfterGameAsync(playerId3, GameMode.Pvp, MatchResults.Win, 20, CancellationToken.None);

        var results = await _repo.GetTopAsync(GameMode.Pvp, 10, CancellationToken.None);

        Assert.HasCount(3, results);
        Assert.AreEqual(30, results[0].TotalPoints);
        Assert.AreEqual(20, results[1].TotalPoints);
        Assert.AreEqual(10, results[2].TotalPoints);
    }

    [TestMethod]
    public async Task GetScoreboardAsync_ReturnsNewestCompletedGamesForRequestedModeLimitedToTop()
    {
        var first = await SeedPlayerAsync("score_a");
        var second = await SeedPlayerAsync("score_b");
        var now = DateTime.UtcNow;
        var expectedGameGuids = new List<Guid>();

        for (var i = 0; i < 12; i++)
        {
            var game = await SeedGameAsync(GameMode.Pvp, GameStatus.Completed, now.AddMinutes(i), false);
            await SeedParticipantAsync(game.GameId, first.PlayerId, 1, i + 1, MatchResults.Win);
            await SeedParticipantAsync(game.GameId, second.PlayerId, 2, i, MatchResults.Loss);
            expectedGameGuids.Insert(0, game.GameGuid);
        }

        var activeGame = await SeedGameAsync(GameMode.Pvp, GameStatus.Active, null, false);
        await SeedParticipantAsync(activeGame.GameId, first.PlayerId, 1, 1, MatchResults.Win);

        var otherModeGame = await SeedGameAsync(GameMode.Pve, GameStatus.Completed, now.AddHours(1), false);
        await SeedParticipantAsync(otherModeGame.GameId, first.PlayerId, 1, 1, MatchResults.Win);

        var results = await _repo.GetScoreboardAsync(GameMode.Pvp, 10, CancellationToken.None);

        Assert.HasCount(10, results);
        CollectionAssert.AreEqual(expectedGameGuids.Take(10).ToList(), results.Select(r => r.GameGuid).ToList());
        Assert.IsTrue(results.All(r => r.Mode == GameMode.Pvp));
        Assert.IsTrue(results.All(r => r.CompletedAt >= now));
    }

    [TestMethod]
    public async Task GetScoreboardAsync_ExcludesGamesCompletedAtOrBeforeLatestReset()
    {
        var admin = await SeedPlayerAsync("reset_admin");
        var first = await SeedPlayerAsync("reset_a");
        var second = await SeedPlayerAsync("reset_b");
        var resetAt = DateTime.UtcNow;

        var before = await SeedGameAsync(GameMode.Pvp, GameStatus.Completed, resetAt.AddSeconds(-1), false);
        var exact = await SeedGameAsync(GameMode.Pvp, GameStatus.Completed, resetAt, false);
        var after = await SeedGameAsync(GameMode.Pvp, GameStatus.Completed, resetAt.AddSeconds(1), false);
        foreach (var game in new[] { before, exact, after })
        {
            await SeedParticipantAsync(game.GameId, first.PlayerId, 1, 7, MatchResults.Win);
            await SeedParticipantAsync(game.GameId, second.PlayerId, 2, 2, MatchResults.Loss);
        }
        await SeedLeaderboardResetAsync(GameMode.Pvp, admin.UserId, resetAt);

        var results = await _repo.GetScoreboardAsync(GameMode.Pvp, 10, CancellationToken.None);

        Assert.HasCount(1, results);
        Assert.AreEqual(after.GameGuid, results[0].GameGuid);
    }

    [TestMethod]
    public async Task GetScoreboardAsync_ReturnsParticipantsInSeatOrderAndIncludesComputer()
    {
        var human = await SeedPlayerAsync("human", "Human");
        var computer = await SeedPlayerAsync("COMPUTER", "COMPUTER");
        var game = await SeedGameAsync(GameMode.Pve, GameStatus.Completed, DateTime.UtcNow, false);

        await SeedParticipantAsync(game.GameId, computer.PlayerId, 2, 1, MatchResults.Loss);
        await SeedParticipantAsync(game.GameId, human.PlayerId, 1, 5, MatchResults.Win);

        var results = await _repo.GetScoreboardAsync(GameMode.Pve, 10, CancellationToken.None);

        Assert.HasCount(1, results);
        Assert.AreEqual("Win", results[0].Result);
        Assert.AreEqual(human.PlayerGuid, results[0].WinnerPlayerGuid);
        Assert.AreEqual(1, results[0].Participants[0].Seat);
        Assert.AreEqual(2, results[0].Participants[1].Seat);
        Assert.AreEqual(human.PlayerGuid, results[0].Participants[0].PlayerGuid);
        Assert.AreEqual("COMPUTER", results[0].Participants[1].Username);
        Assert.AreEqual("COMPUTER", results[0].Participants[1].DisplayName);
        Assert.AreEqual(1, results[0].Participants[1].FinalScore);
    }

    [TestMethod]
    public void ScoreboardDtoTypes_DoNotExposeInternalIds()
    {
        AssertDtoHasNoInternalId(typeof(ScoreboardMatchDto));
        AssertDtoHasNoInternalId(typeof(ScoreboardParticipantDto));
        AssertDtoHasNoInternalId(typeof(ScoreboardMatchResponseDto));
        AssertDtoHasNoInternalId(typeof(ScoreboardParticipantResponseDto));
    }

    private static async Task<SeededPlayer> SeedPlayerAsync(string username = "lb_player", string? displayName = null)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            WITH u AS (
                INSERT INTO users (username)
                VALUES (@username)
                RETURNING id
            ),
            p AS (
                INSERT INTO players (user_id, guid, display_name)
                SELECT id, gen_random_uuid(), @displayName FROM u
                RETURNING id, guid, user_id
            )
            SELECT p.id, p.guid, p.user_id FROM p;
            """;
        cmd.Parameters.AddWithValue("username", username);
        cmd.Parameters.AddWithValue("displayName", (object?)displayName ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new SeededPlayer(reader.GetInt32(0), reader.GetInt32(2), reader.GetGuid(1));
    }

    private static async Task<SeededGame> SeedGameAsync(GameMode mode, GameStatus status, DateTime? completedAt, bool isDraw)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            INSERT INTO games (game_mode, total_rounds, status, is_draw, expected_players, started_at, completed_at)
            VALUES (@mode, 5, @status, @isDraw, 2, @startedAt, @completedAt)
            RETURNING id, guid;
            """;
        cmd.Parameters.AddWithValue("mode", (short)mode);
        cmd.Parameters.AddWithValue("status", (short)status);
        cmd.Parameters.AddWithValue("isDraw", isDraw);
        cmd.Parameters.AddWithValue("startedAt", DateTime.UtcNow.AddMinutes(-10));
        cmd.Parameters.AddWithValue("completedAt", (object?)completedAt ?? DBNull.Value);
        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new SeededGame(reader.GetInt32(0), reader.GetGuid(1));
    }

    private static async Task SeedParticipantAsync(int gameId, int playerId, short seat, int score, MatchResults result)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            INSERT INTO game_participants (game_id, player_id, seat_number, total_score, rounds_won, rounds_lost, rounds_drawn, match_result, is_connected)
            VALUES (@gameId, @playerId, @seat, @score, 0, 0, 0, @result, true);
            """;
        cmd.Parameters.AddWithValue("gameId", gameId);
        cmd.Parameters.AddWithValue("playerId", playerId);
        cmd.Parameters.AddWithValue("seat", seat);
        cmd.Parameters.AddWithValue("score", score);
        cmd.Parameters.AddWithValue("result", (short)result);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task SeedLeaderboardResetAsync(GameMode mode, int userId, DateTime resetAt)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = """
            INSERT INTO leaderboard_resets (game_mode, reset_by_user_id, reset_at)
            VALUES (@mode, @userId, @resetAt);
            """;
        cmd.Parameters.AddWithValue("mode", (short)mode);
        cmd.Parameters.AddWithValue("userId", userId);
        cmd.Parameters.AddWithValue("resetAt", resetAt);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AssertDtoHasNoInternalId(Type dtoType)
    {
        foreach (var property in dtoType.GetProperties())
        {
            Assert.IsFalse(property.Name.Equals("Id", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(property.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && property.PropertyType == typeof(int));
        }
    }

    private static async Task DeactivateLeaderboardRowAsync(int playerId, GameMode mode)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = "UPDATE leaderboard SET is_active = false WHERE player_id = @p AND game_mode = @m";
        cmd.Parameters.AddWithValue("p", playerId);
        cmd.Parameters.AddWithValue("m", (short)mode);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<LeaderboardRow?> ReadLeaderboardRowAsync(int playerId, GameMode mode)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = "SELECT total_wins, total_losses, total_draws, total_points, games_played, is_active FROM leaderboard WHERE player_id = @p AND game_mode = @m AND is_active = true";
        cmd.Parameters.AddWithValue("p", playerId);
        cmd.Parameters.AddWithValue("m", (short)mode);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new LeaderboardRow(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetBoolean(5));
    }

    private static async Task<List<LeaderboardRow>> ReadAllLeaderboardRowsAsync(int playerId, GameMode mode)
    {
        await using var cmd = (NpgsqlCommand)((NpgsqlConnection)DbConnection).CreateCommand();
        cmd.CommandText = "SELECT total_wins, total_losses, total_draws, total_points, games_played, is_active FROM leaderboard WHERE player_id = @p AND game_mode = @m";
        cmd.Parameters.AddWithValue("p", playerId);
        cmd.Parameters.AddWithValue("m", (short)mode);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<LeaderboardRow>();
        while (await reader.ReadAsync())
            rows.Add(new LeaderboardRow(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetBoolean(5)));
        return rows;
    }

    private sealed record LeaderboardRow(int TotalWins, int TotalLosses, int TotalDraws, int TotalPoints, int GamesPlayed, bool IsActive);
    private sealed record SeededPlayer(int PlayerId, int UserId, Guid PlayerGuid);
    private sealed record SeededGame(int GameId, Guid GameGuid);
}
