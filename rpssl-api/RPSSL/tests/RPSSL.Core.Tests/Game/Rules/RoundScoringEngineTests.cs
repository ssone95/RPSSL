using RPSSL.Core.Enums;
using RPSSL.Core.Game.Results;
using RPSSL.Core.Game.Rules;

namespace RPSSL.Core.Tests.Game.Rules;

[TestClass]
public class RoundScoringEngineTests
{
    #region ScoreRoundResults - argument validation tests

    [TestMethod]
    public void ScoreRoundResults_NullRoundStats_ShouldThrowArgumentException()
    {
        // Arrange
        var engine = new MockSetup().GetInstance();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => engine.ScoreRoundResults(null!));
    }

    #endregion

    #region ScoreRoundResults - single player score tests

    [TestMethod]
    [DataRow(RoundResults.Win, 2)]
    [DataRow(RoundResults.Loss, 0)]
    [DataRow(RoundResults.Draw, 1)]
    public void ScoreRoundResults_SingleResult_ShouldReturnCorrectScore(RoundResults roundResult, int expectedScore)
    {
        // Arrange
        var mocks = new MockSetup();
        var playerId = Guid.NewGuid();
        var opponentId = Guid.NewGuid();

        var roundStats = mocks.BuildRoundStats(
        [
            (playerId, opponentId, roundResult)
        ]);

        var engine = mocks.GetInstance();

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(mocks.GameId, result.GameId);
        Assert.AreEqual(mocks.RoundId, result.RoundId);
        Assert.IsNotNull(result.Value);

        var playerEntry = result.Value.Single(e => e.PlayerId == playerId);
        Assert.AreEqual(expectedScore, playerEntry.Score);
    }

    #endregion

    #region ScoreRoundResults - PVP two player tests

    [TestMethod]
    // Player 1 wins: gets PointsPerWin=2, Player 2 loses: gets PointsPerLoss=0
    [DataRow(RoundResults.Win, RoundResults.Loss, 2, 0)]
    // Player 1 loses: gets PointsPerLoss=0, Player 2 wins: gets PointsPerWin=2
    [DataRow(RoundResults.Loss, RoundResults.Win, 0, 2)]
    // Both draw: both get PointsPerDraw=1
    [DataRow(RoundResults.Draw, RoundResults.Draw, 1, 1)]
    public void ScoreRoundResults_PVP_ShouldReturnCorrectScoresForBothPlayers(
        RoundResults player1Result,
        RoundResults player2Result,
        int expectedPlayer1Score,
        int expectedPlayer2Score)
    {
        // Arrange
        var mocks = new MockSetup();
        var player1Id = Guid.NewGuid();
        var player2Id = Guid.NewGuid();

        var roundStats = mocks.BuildRoundStats(
        [
            (player1Id, player2Id, player1Result),
            (player2Id, player1Id, player2Result)
        ]);

        var engine = mocks.GetInstance();

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Value);
        Assert.HasCount(2, result.Value);

        var player1Entry = result.Value.Single(e => e.PlayerId == player1Id);
        var player2Entry = result.Value.Single(e => e.PlayerId == player2Id);

        Assert.AreEqual(expectedPlayer1Score, player1Entry.Score);
        Assert.AreEqual(expectedPlayer2Score, player2Entry.Score);
    }

    #endregion

    #region ScoreRoundResults - multiplayer aggregation tests

    [TestMethod]
    public void ScoreRoundResults_PVPMultiplayer_ShouldAggregateScoresPerPlayer()
    {
        // Arrange
        var mocks = new MockSetup();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var p3 = Guid.NewGuid();

        // p1: Win + Win -> 4 pts
        // p2: Loss + Loss -> 0 pts
        // p3: Loss + Loss -> 0 pts
        var roundStats = mocks.BuildRoundStats(
        [
            (p1, p2, RoundResults.Win),
            (p1, p3, RoundResults.Win),
            (p2, p1, RoundResults.Loss),
            (p2, p3, RoundResults.Loss),
            (p3, p1, RoundResults.Loss),
            (p3, p2, RoundResults.Loss)
        ]);

        var engine = mocks.GetInstance();

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Value);
        Assert.HasCount(3, result.Value);

        Assert.AreEqual(4, result.Value.Single(e => e.PlayerId == p1).Score);
        Assert.AreEqual(0, result.Value.Single(e => e.PlayerId == p2).Score);
        Assert.AreEqual(0, result.Value.Single(e => e.PlayerId == p3).Score);
    }

    [TestMethod]
    public void ScoreRoundResults_PVPMultiplayer_MixedResults_ShouldAggregateCorrectly()
    {
        // Arrange
        var mocks = new MockSetup();
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var p3 = Guid.NewGuid();

        // p1: Win + Draw -> 2 + 1 = 3 pts
        // p2: Loss + Win -> 0 + 2 = 2 pts
        // p3: Draw + Loss -> 1 + 0 = 1 pt
        var roundStats = mocks.BuildRoundStats(
        [
            (p1, p2, RoundResults.Win),
            (p1, p3, RoundResults.Draw),
            (p2, p1, RoundResults.Loss),
            (p2, p3, RoundResults.Win),
            (p3, p1, RoundResults.Draw),
            (p3, p2, RoundResults.Loss)
        ]);

        var engine = mocks.GetInstance();

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Value);
        Assert.HasCount(3, result.Value);

        Assert.AreEqual(3, result.Value.Single(e => e.PlayerId == p1).Score);
        Assert.AreEqual(2, result.Value.Single(e => e.PlayerId == p2).Score);
        Assert.AreEqual(1, result.Value.Single(e => e.PlayerId == p3).Score);
    }

    #endregion

    #region ScoreRoundResults - custom scoring configuration tests

    [TestMethod]
    [DataRow(3, 0, 1, RoundResults.Win,  3)]
    [DataRow(3, 0, 1, RoundResults.Loss, 0)]
    [DataRow(3, 0, 1, RoundResults.Draw, 1)]
    [DataRow(5, 2, 3, RoundResults.Win,  5)]
    [DataRow(5, 2, 3, RoundResults.Loss, 2)]
    [DataRow(5, 2, 3, RoundResults.Draw, 3)]
    public void ScoreRoundResults_CustomScoringConfig_ShouldApplyCorrectPoints(
        int pointsPerWin,
        int pointsPerLoss,
        int pointsPerDraw,
        RoundResults roundResult,
        int expectedScore)
    {
        // Arrange
        var mocks = new MockSetup();
        var playerId = Guid.NewGuid();
        var opponentId = Guid.NewGuid();

        var roundStats = mocks.BuildRoundStats(
        [
            (playerId, opponentId, roundResult)
        ]);

        var engine = mocks.GetInstance(pointsPerWin, pointsPerLoss, pointsPerDraw);

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNotNull(result.Value);

        var playerEntry = result.Value.Single(e => e.PlayerId == playerId);
        Assert.AreEqual(expectedScore, playerEntry.Score);
    }

    #endregion

    #region ScoreRoundResults - metadata propagation tests

    [TestMethod]
    public void ScoreRoundResults_ShouldPropagateGameIdAndRoundId()
    {
        // Arrange
        var mocks = new MockSetup();
        var playerId = Guid.NewGuid();
        var opponentId = Guid.NewGuid();

        var roundStats = mocks.BuildRoundStats(
        [
            (playerId, opponentId, RoundResults.Win)
        ]);

        var engine = mocks.GetInstance();

        // Act
        var result = engine.ScoreRoundResults(roundStats);

        // Assert
        Assert.AreEqual(mocks.GameId, result.GameId);
        Assert.AreEqual(mocks.RoundId, result.RoundId);
    }

    #endregion

    #region Test data and mocks

    private class MockSetup
    {
        public Guid GameId { get; } = Guid.NewGuid();
        public Guid RoundId { get; } = Guid.NewGuid();

        public RoundStats BuildRoundStats(List<(Guid PlayerId, Guid OpponentId, RoundResults Result)> entries)
        {
            var roundResults = entries.Select(e => e.Result switch
            {
                RoundResults.Win  => RoundResult.Win(GameId, RoundId, e.PlayerId, e.OpponentId, Move.Rock, Move.Scissors),
                RoundResults.Loss => RoundResult.Loss(GameId, RoundId, e.PlayerId, e.OpponentId, Move.Rock, Move.Paper),
                RoundResults.Draw => RoundResult.Draw(GameId, RoundId, e.PlayerId, e.OpponentId, Move.Rock, Move.Rock),
                _ => throw new ArgumentOutOfRangeException()
            }).ToList();

            return RoundStats.Create(GameId, RoundId, roundResults);
        }

        public RoundScoringEngine GetInstance(int pointsPerWin = 2, int pointsPerLoss = 0, int pointsPerDraw = 1)
        {
            return new RoundScoringEngine
            {
                PointsPerWin = pointsPerWin,
                PointsPerLoss = pointsPerLoss,
                PointsPerDraw = pointsPerDraw
            };
        }
    }

    #endregion
}

