using RPSSL.Core.Common;
using RPSSL.Core.Enums;

namespace RPSSL.Core.Game.Results;

public class RoundResult : Result
{
    private RoundResult(bool isSuccess, string? errorMessage = null) : base(isSuccess, errorMessage)
    {
    }

    public Guid RoundId { get; protected set; }
    public Guid GameId { get; protected set; }
    public Guid PlayerId { get; protected set; }
    public Guid OpponentId { get; protected set; }
    public Move PlayerMove { get; protected set; }
    public Move OpponentMove { get; protected set; }
    public RoundResults Result { get; private set; }

    public static RoundResult Win(Guid gameId, Guid roundId, Guid playerId, Guid opponentId, Move playerMove, Move opponentMove)
    {
        return new RoundResult(true)
        {
            RoundId = roundId,
            GameId = gameId,
            PlayerId = playerId,
            OpponentId = opponentId,
            PlayerMove = playerMove,
            OpponentMove = opponentMove,
            Result = RoundResults.Win
        };
    }

    public static RoundResult Loss(Guid gameId, Guid roundId, Guid playerId, Guid opponentId, Move playerMove, Move opponentMove)
    {
        return new RoundResult(true)
        {
            RoundId = roundId,
            GameId = gameId,
            PlayerId = playerId,
            OpponentId = opponentId,
            PlayerMove = playerMove,
            OpponentMove = opponentMove,
            Result = RoundResults.Loss
        };
    }

    public static RoundResult Draw(Guid gameId, Guid roundId, Guid playerId, Guid opponentId, Move playerMove, Move opponentMove)
    {
        return new RoundResult(true)
        {
            RoundId = roundId,
            GameId = gameId,
            PlayerId = playerId,
            OpponentId = opponentId,
            PlayerMove = playerMove,
            OpponentMove = opponentMove,
            Result = RoundResults.Draw
        };
    }
}

public class RoundStats : Result<List<RoundResult>>
{
    public Guid GameId { get; protected set; }
    public Guid RoundId { get; protected set; }

    private RoundStats(Guid gameId, Guid roundId, List<RoundResult> roundResults) : base(true)
    {
        GameId = gameId;
        RoundId = roundId;
        Value = roundResults;
    }

    public static RoundStats Create(Guid gameId, Guid roundId, List<RoundResult> roundResults)
    {
        return new RoundStats(gameId, roundId, roundResults);
    }
}

public record RoundStatScoreEntry
{
    public Guid PlayerId { get; init; }
    public int Score { get; init; }
    
    private RoundStatScoreEntry(Guid playerId, int score)
    {
        PlayerId = playerId;
        Score = score;
    }

    public static RoundStatScoreEntry Create(Guid playerId, int score)
    {
        return new RoundStatScoreEntry(playerId, score);
    }
}

public class RoundStatScores : Result<List<RoundStatScoreEntry>>
{
    public Guid GameId { get; protected set; }
    public Guid RoundId { get; protected set; }
    
    protected RoundStatScores(Guid gameId, Guid roundId, bool isSuccess, string? errorMessage = null) : base(isSuccess, errorMessage)
    {
        GameId = gameId;
        RoundId = roundId;
    }

    public static RoundStatScores Create(Guid gameId, Guid roundId, List<RoundStatScoreEntry> roundStatScores)
    {
        return new RoundStatScores(gameId, roundId, true)
        {
            Value = roundStatScores
        };
    }
}