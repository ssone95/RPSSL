using RPSSL.Core.Enums;
using RPSSL.Core.Game.Results;

namespace RPSSL.Core.Tests.Game.Results;

[TestClass]
public class GameResultTests
{
    [TestMethod]
    public void Win_ShouldSetMatchResultAndStats()
    {
        var result = GameResult.Win(playerScore: 10, roundsWon: 3, roundsLost: 1, drawRounds: 1, totalRoundsPlayed: 5);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(MatchResults.Win, result.MatchResult);
        Assert.AreEqual(10, result.PlayerScore);
        Assert.AreEqual(3, result.RoundsWon);
        Assert.AreEqual(1, result.RoundsLost);
        Assert.AreEqual(1, result.DrawRounds);
        Assert.AreEqual(5, result.TotalRoundsPlayed);
    }

    [TestMethod]
    public void Loss_ShouldSetMatchResultAndStats()
    {
        var result = GameResult.Loss(playerScore: 2, roundsWon: 1, roundsLost: 3, drawRounds: 0, totalRoundsPlayed: 4);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(MatchResults.Loss, result.MatchResult);
        Assert.AreEqual(2, result.PlayerScore);
        Assert.AreEqual(1, result.RoundsWon);
        Assert.AreEqual(3, result.RoundsLost);
    }

    [TestMethod]
    public void Draw_ShouldSetMatchResultAndStats()
    {
        var result = GameResult.Draw(playerScore: 5, roundsWon: 2, roundsLost: 2, drawRounds: 1, totalRoundsPlayed: 5);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(MatchResults.Draw, result.MatchResult);
        Assert.AreEqual(5, result.PlayerScore);
        Assert.AreEqual(1, result.DrawRounds);
    }
}


