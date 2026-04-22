using RPSSL.Core.Enums;
using RPSSL.Core.Game.Players;
using RPSSL.Core.Game.Rules;

namespace RPSSL.Core.Tests.Game.Rules;

[TestClass]
public class MoveProcessingEngineTests
{
    
    #region Play Move functionality tests
    [TestMethod]
    // Rock combinations
    [DataRow(Move.Rock, Move.Rock, RoundResults.Draw)]
    [DataRow(Move.Rock, Move.Paper, RoundResults.Loss)]
    [DataRow(Move.Rock, Move.Scissors, RoundResults.Win)]
    [DataRow(Move.Rock, Move.Lizard, RoundResults.Win)]
    [DataRow(Move.Rock, Move.Spock, RoundResults.Loss)]
    // Paper combinations
    [DataRow(Move.Paper, Move.Rock, RoundResults.Win)]
    [DataRow(Move.Paper, Move.Paper, RoundResults.Draw)]
    [DataRow(Move.Paper, Move.Scissors, RoundResults.Loss)]
    [DataRow(Move.Paper, Move.Lizard, RoundResults.Loss)]
    [DataRow(Move.Paper, Move.Spock, RoundResults.Win)]
    // Scissors combinations
    [DataRow(Move.Scissors, Move.Rock, RoundResults.Loss)]
    [DataRow(Move.Scissors, Move.Paper, RoundResults.Win)]
    [DataRow(Move.Scissors, Move.Scissors, RoundResults.Draw)]
    [DataRow(Move.Scissors, Move.Lizard, RoundResults.Win)]
    [DataRow(Move.Scissors, Move.Spock, RoundResults.Loss)]
    // Lizard combinations
    [DataRow(Move.Lizard, Move.Rock, RoundResults.Loss)]
    [DataRow(Move.Lizard, Move.Paper, RoundResults.Win)]
    [DataRow(Move.Lizard, Move.Scissors, RoundResults.Loss)]
    [DataRow(Move.Lizard, Move.Lizard, RoundResults.Draw)]
    [DataRow(Move.Lizard, Move.Spock, RoundResults.Win)]
    // Spock combinations
    [DataRow(Move.Spock, Move.Rock, RoundResults.Win)]
    [DataRow(Move.Spock, Move.Paper, RoundResults.Loss)]
    [DataRow(Move.Spock, Move.Scissors, RoundResults.Win)]
    [DataRow(Move.Spock, Move.Lizard, RoundResults.Loss)]
    [DataRow(Move.Spock, Move.Spock, RoundResults.Draw)]
    public void Round_PlayMove_ShouldReturnCorrectResult(Move player1Move, Move player2Move, RoundResults expectedResult)
    {
        // Arrange
        var mocks = new MockSetup();
        var p1Move = new PlayerMove(Guid.NewGuid(), player1Move);
        var p2Move =  new PlayerMove(Guid.NewGuid(), player2Move);
        var playMovePair = new PlayerMovePair(mocks.GameId, mocks.RoundId, p1Move, p2Move);
        var moveProcessingEngine = mocks.GetInstance();
        // Act
        var result = moveProcessingEngine.PlayMove(playMovePair);
        
        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedResult, result.Result);
        Assert.AreEqual(player1Move, result.PlayerMove);
        Assert.AreEqual(player2Move, result.OpponentMove);
    }
    #endregion
    
    #region Play Round functionality tests
    [TestMethod]
    public void PlayRound_PVPMultiplayer_ShouldReturnCorrectRoundResults()
    {
        // Arrange
        var mocks = new MockSetup().SetupPlayerMoves(
        [
            (Guid.NewGuid(), Move.Rock),
            (Guid.NewGuid(), Move.Paper),
            (Guid.NewGuid(), Move.Scissors),
            (Guid.NewGuid(), Move.Lizard),
            (Guid.NewGuid(), Move.Spock)
        ]);
        var moveProcessingEngine = mocks.GetInstance();
        
        // Act
        var result = moveProcessingEngine.PlayRound(mocks.GameId, mocks.RoundId, mocks.PlayerMoves);
        
        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(mocks.GameId, result.GameId);
        Assert.AreEqual(mocks.RoundId, result.RoundId);
        
        Assert.IsNotNull(result.Value);
        Assert.HasCount(20, result.Value);
        
        // Rock vs Paper -> Loss
        Assert.AreEqual(Move.Rock, result.Value[0].PlayerMove);
        Assert.AreEqual(Move.Paper, result.Value[0].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[0].Result);
        
        // Rock vs Scissors -> Win
        Assert.AreEqual(Move.Rock, result.Value[1].PlayerMove);
        Assert.AreEqual(Move.Scissors, result.Value[1].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[1].Result);
        
        // Rock vs Lizard -> Win
        Assert.AreEqual(Move.Rock, result.Value[2].PlayerMove);
        Assert.AreEqual(Move.Lizard, result.Value[2].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[2].Result);
        
        // Rock vs Spock -> Loss
        Assert.AreEqual(Move.Rock, result.Value[3].PlayerMove);
        Assert.AreEqual(Move.Spock, result.Value[3].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[3].Result);
        
        // Paper vs Rock -> Win
        Assert.AreEqual(Move.Paper, result.Value[4].PlayerMove);
        Assert.AreEqual(Move.Rock, result.Value[4].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[4].Result);
        
        // Paper vs Scissors -> Loss
        Assert.AreEqual(Move.Paper, result.Value[5].PlayerMove);
        Assert.AreEqual(Move.Scissors, result.Value[5].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[5].Result);
        
        // Paper vs Lizard -> Loss
        Assert.AreEqual(Move.Paper, result.Value[6].PlayerMove);
        Assert.AreEqual(Move.Lizard, result.Value[6].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[6].Result);
        
        // Paper vs Spock -> Win
        Assert.AreEqual(Move.Paper, result.Value[7].PlayerMove);
        Assert.AreEqual(Move.Spock, result.Value[7].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[7].Result);
        
        // Scissors vs Rock -> Loss
        Assert.AreEqual(Move.Scissors, result.Value[8].PlayerMove);
        Assert.AreEqual(Move.Rock, result.Value[8].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[8].Result);
        
        // Scissors vs Paper -> Win
        Assert.AreEqual(Move.Scissors, result.Value[9].PlayerMove);
        Assert.AreEqual(Move.Paper, result.Value[9].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[9].Result);
        
        // Scissors vs Lizard -> Win
        Assert.AreEqual(Move.Scissors, result.Value[10].PlayerMove);
        Assert.AreEqual(Move.Lizard, result.Value[10].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[10].Result);
        
        // Scissors vs Spock -> Loss
        Assert.AreEqual(Move.Scissors, result.Value[11].PlayerMove);
        Assert.AreEqual(Move.Spock, result.Value[11].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[11].Result);
        
        // Lizard vs Rock -> Loss
        Assert.AreEqual(Move.Lizard, result.Value[12].PlayerMove);
        Assert.AreEqual(Move.Rock, result.Value[12].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[12].Result);
        
        // Lizard vs Paper -> Win
        Assert.AreEqual(Move.Lizard, result.Value[13].PlayerMove);
        Assert.AreEqual(Move.Paper, result.Value[13].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[13].Result);
        
        // Lizard vs Scissors -> Loss
        Assert.AreEqual(Move.Lizard, result.Value[14].PlayerMove);
        Assert.AreEqual(Move.Scissors, result.Value[14].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[14].Result);
        
        // Lizard vs Spock -> Win
        Assert.AreEqual(Move.Lizard, result.Value[15].PlayerMove);
        Assert.AreEqual(Move.Spock, result.Value[15].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[15].Result);
        
        // Spock vs Rock -> Win
        Assert.AreEqual(Move.Spock, result.Value[16].PlayerMove);
        Assert.AreEqual(Move.Rock, result.Value[16].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[16].Result);
        
        // Spock vs Paper -> Loss
        Assert.AreEqual(Move.Spock, result.Value[17].PlayerMove);
        Assert.AreEqual(Move.Paper, result.Value[17].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[17].Result);
        
        // Spock vs Scissors -> Win
        Assert.AreEqual(Move.Spock, result.Value[18].PlayerMove);
        Assert.AreEqual(Move.Scissors, result.Value[18].OpponentMove);
        Assert.AreEqual(RoundResults.Win, result.Value[18].Result);
        
        // Spock vs Lizard -> Loss
        Assert.AreEqual(Move.Spock, result.Value[19].PlayerMove);
        Assert.AreEqual(Move.Lizard, result.Value[19].OpponentMove);
        Assert.AreEqual(RoundResults.Loss, result.Value[19].Result);
    }

    [TestMethod]
    
    // Rock combinations
    [DataRow(Move.Rock, Move.Rock, RoundResults.Draw)]
    [DataRow(Move.Rock, Move.Paper, RoundResults.Loss)]
    [DataRow(Move.Rock, Move.Scissors, RoundResults.Win)]
    [DataRow(Move.Rock, Move.Lizard, RoundResults.Win)]
    [DataRow(Move.Rock, Move.Spock, RoundResults.Loss)]
    // Paper combinations
    [DataRow(Move.Paper, Move.Rock, RoundResults.Win)]
    [DataRow(Move.Paper, Move.Paper, RoundResults.Draw)]
    [DataRow(Move.Paper, Move.Scissors, RoundResults.Loss)]
    [DataRow(Move.Paper, Move.Lizard, RoundResults.Loss)]
    [DataRow(Move.Paper, Move.Spock, RoundResults.Win)]
    // Scissors combinations
    [DataRow(Move.Scissors, Move.Rock, RoundResults.Loss)]
    [DataRow(Move.Scissors, Move.Paper, RoundResults.Win)]
    [DataRow(Move.Scissors, Move.Scissors, RoundResults.Draw)]
    [DataRow(Move.Scissors, Move.Lizard, RoundResults.Win)]
    [DataRow(Move.Scissors, Move.Spock, RoundResults.Loss)]
    // Lizard combinations
    [DataRow(Move.Lizard, Move.Rock, RoundResults.Loss)]
    [DataRow(Move.Lizard, Move.Paper, RoundResults.Win)]
    [DataRow(Move.Lizard, Move.Scissors, RoundResults.Loss)]
    [DataRow(Move.Lizard, Move.Lizard, RoundResults.Draw)]
    [DataRow(Move.Lizard, Move.Spock, RoundResults.Win)]
    // Spock combinations
    [DataRow(Move.Spock, Move.Rock, RoundResults.Win)]
    [DataRow(Move.Spock, Move.Paper, RoundResults.Loss)]
    [DataRow(Move.Spock, Move.Scissors, RoundResults.Win)]
    [DataRow(Move.Spock, Move.Lizard, RoundResults.Loss)]
    [DataRow(Move.Spock, Move.Spock, RoundResults.Draw)]
    public void PlayRound_PVPRoundResults_ShouldBeCorrect(Move player1Move, Move player2Move, RoundResults player1Result)
    {
        // Arrange
        var mocks = new MockSetup().SetupPlayerMoves(
        [
            (Guid.NewGuid(), player1Move),
            (Guid.NewGuid(), player2Move)
        ]);
        var moveProcessingEngine = mocks.GetInstance();
        
        // Act
        var result = moveProcessingEngine.PlayRound(mocks.GameId, mocks.RoundId, mocks.PlayerMoves);
        
        // Assert
        Assert.IsNotNull(result);
        
        Assert.IsNotNull(result.Value);
        Assert.AreEqual(player1Move, result.Value[0].PlayerMove);
        Assert.AreEqual(player2Move, result.Value[0].OpponentMove);
        Assert.AreEqual(player1Result, result.Value[0].Result);
    }
    #endregion

    #region Test data and mocks
    private class MockSetup
    {
        public Guid GameId { get; } = Guid.NewGuid();
        public Guid RoundId { get; } = Guid.NewGuid();

        public List<PlayerMove> PlayerMoves { get; } = [];

        public MockSetup SetupPlayerMoves(List<(Guid PlayerId, Move Move)> playerMoves)
        {
            PlayerMoves.Clear();
            PlayerMoves.AddRange(playerMoves.Select(p => new PlayerMove(p.PlayerId, p.Move)));

            return this;
        }
        
        public MoveProcessingEngine GetInstance()
        {
            return new MoveProcessingEngine();
        }
    }
    #endregion
}