using Moq;
using RPSSL.Application.Services.Game;
using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Entities.Leaderboard;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class LeaderboardFacadeServiceTests
{
    [TestMethod]
    public async Task GetLeaderboardAsync_MapsRankAndDelegatesClampedTop()
    {
        var firstPlayerGuid = Guid.NewGuid();
        var secondPlayerGuid = Guid.NewGuid();
        var setup = new MockSetup()
            .WithLeaderboard(GameMode.Pvp, 100, [
                new LeaderboardEntryDto { PlayerGuid = firstPlayerGuid, Username = "alice", DisplayName = "Alice", GameMode = (short)GameMode.Pvp, TotalWins = 3, TotalPoints = 9, GamesPlayed = 3 },
                new LeaderboardEntryDto { PlayerGuid = secondPlayerGuid, Username = "bob", DisplayName = "Bob", GameMode = (short)GameMode.Pvp, TotalWins = 2, TotalPoints = 6, GamesPlayed = 2 }
            ]);

        var result = await setup.GetInstance().GetLeaderboardAsync(GameMode.Pvp, 500, CancellationToken.None);

        Assert.HasCount(2, result);
        Assert.AreEqual(1, result[0].Rank);
        Assert.AreEqual(2, result[1].Rank);
        Assert.AreEqual(firstPlayerGuid, result[0].PlayerGuid);
        setup.LeaderboardRepository.Verify(r => r.GetTopAsync(GameMode.Pvp, 100, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task GetScoreboardAsync_MapsRepositoryMatchesWithParticipantsInOrder()
    {
        var winnerGuid = Guid.NewGuid();
        var loserGuid = Guid.NewGuid();
        var gameGuid = Guid.NewGuid();
        var completedAt = DateTime.UtcNow;
        var setup = new MockSetup()
            .WithScoreboard(GameMode.Pvp, [
                new ScoreboardMatchDto(
                    gameGuid,
                    GameMode.Pvp,
                    completedAt,
                    "Win",
                    winnerGuid,
                    [
                        new ScoreboardParticipantDto(winnerGuid, "alice", "Alice", 1, 8, "Win"),
                        new ScoreboardParticipantDto(loserGuid, "bob", "Bob", 2, 3, "Loss")
                    ])
            ]);

        var result = await setup.GetInstance().GetScoreboardAsync(GameMode.Pvp, CancellationToken.None);

        Assert.HasCount(1, result);
        Assert.AreEqual(gameGuid, result[0].GameGuid);
        Assert.AreEqual(completedAt, result[0].CompletedAt);
        Assert.AreEqual(winnerGuid, result[0].WinnerPlayerGuid);
        Assert.AreEqual(1, result[0].Participants[0].Seat);
        Assert.AreEqual(2, result[0].Participants[1].Seat);
        setup.LeaderboardRepository.Verify(r => r.GetScoreboardAsync(GameMode.Pvp, 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task GetScoreboardAsync_RepositoryEmptyAfterResetCutoff_ReturnsEmptyResult()
    {
        var setup = new MockSetup().WithScoreboard(GameMode.Pve, []);

        var result = await setup.GetInstance().GetScoreboardAsync(GameMode.Pve, CancellationToken.None);

        Assert.IsEmpty(result);
    }

    [TestMethod]
    public async Task ResetModeAsync_DelegatesToExistingLeaderboardResetService()
    {
        var setup = new MockSetup().WithResetDelegation(GameMode.PvpMultiplayer, "reset");

        await setup.GetInstance().ResetModeAsync(GameMode.PvpMultiplayer, "reset", CancellationToken.None);

        setup.LeaderboardAdminService.Verify(s => s.ResetModeAsync(GameMode.PvpMultiplayer, "reset", It.IsAny<CancellationToken>()), Times.Once);
        setup.LeaderboardRepository.Verify(r => r.ResetModeAsync(It.IsAny<GameMode>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private class MockSetup
    {
        public Mock<ILeaderboardRepository> LeaderboardRepository { get; } = new();
        public Mock<ILeaderboardAdminService> LeaderboardAdminService { get; } = new();

        public MockSetup WithLeaderboard(GameMode mode, int top, IReadOnlyList<LeaderboardEntryDto> entries)
        {
            LeaderboardRepository
                .Setup(r => r.GetTopAsync(mode, top, It.IsAny<CancellationToken>()))
                .ReturnsAsync(entries);
            return this;
        }

        public MockSetup WithScoreboard(GameMode mode, IReadOnlyList<ScoreboardMatchDto> matches)
        {
            LeaderboardRepository
                .Setup(r => r.GetScoreboardAsync(mode, 10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(matches);
            return this;
        }

        public MockSetup WithResetDelegation(GameMode mode, string? reason)
        {
            LeaderboardAdminService
                .Setup(s => s.ResetModeAsync(mode, reason, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            return this;
        }

        public LeaderboardFacadeService GetInstance() =>
            new(LeaderboardRepository.Object, LeaderboardAdminService.Object);
    }
}
