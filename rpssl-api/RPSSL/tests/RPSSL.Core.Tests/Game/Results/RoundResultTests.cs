using RPSSL.Core.Enums;
using RPSSL.Core.Game.Results;

namespace RPSSL.Core.Tests.Game.Results;

[TestClass]
public class RoundResultTests
{
    [TestMethod]
    public void Win_ShouldSetAllProperties()
    {
        var gameId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        var opponentId = Guid.NewGuid();

        var result = RoundResult.Win(gameId, roundId, playerId, opponentId, Move.Rock, Move.Scissors);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(RoundResults.Win, result.Result);
        Assert.AreEqual(gameId, result.GameId);
        Assert.AreEqual(roundId, result.RoundId);
        Assert.AreEqual(playerId, result.PlayerId);
        Assert.AreEqual(opponentId, result.OpponentId);
        Assert.AreEqual(Move.Rock, result.PlayerMove);
        Assert.AreEqual(Move.Scissors, result.OpponentMove);
    }

    [TestMethod]
    public void Loss_ShouldSetResultToLoss()
    {
        var result = RoundResult.Loss(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, Move.Paper, Move.Scissors);
        Assert.AreEqual(RoundResults.Loss, result.Result);
    }

    [TestMethod]
    public void Draw_ShouldSetResultToDraw()
    {
        var result = RoundResult.Draw(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, Move.Rock, Move.Rock);
        Assert.AreEqual(RoundResults.Draw, result.Result);
    }
}

[TestClass]
public class RoundStatsTests
{
    [TestMethod]
    public void Create_ShouldSetGameIdRoundIdAndResults()
    {
        var gameId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var results = new List<RoundResult>
        {
            RoundResult.Win(gameId, roundId, Guid.NewGuid(), Guid.NewGuid(), Move.Rock, Move.Scissors)
        };

        var stats = RoundStats.Create(gameId, roundId, results);

        Assert.AreEqual(gameId, stats.GameId);
        Assert.AreEqual(roundId, stats.RoundId);
        Assert.IsNotNull(stats.Value);
        Assert.HasCount(1, stats.Value);
    }
}

[TestClass]
public class RoundStatScoresTests
{
    [TestMethod]
    public void Create_ShouldSetScoreEntries()
    {
        var gameId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var p1 = Guid.NewGuid();

        var entries = new List<RoundStatScoreEntry>
        {
            RoundStatScoreEntry.Create(p1, 4)
        };

        var scores = RoundStatScores.Create(gameId, roundId, entries);

        Assert.AreEqual(gameId, scores.GameId);
        Assert.AreEqual(roundId, scores.RoundId);
        Assert.IsNotNull(scores.Value);
        Assert.AreEqual(4, scores.Value.Single(e => e.PlayerId == p1).Score);
    }
}

