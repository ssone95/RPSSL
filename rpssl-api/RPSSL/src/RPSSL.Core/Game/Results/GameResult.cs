using RPSSL.Core.Common;
using RPSSL.Core.Enums;

namespace RPSSL.Core.Game.Results;

public class GameResult : Result
{
    public MatchResults MatchResult { get; init; }
    public int PlayerScore { get; init; }
    public int RoundsWon { get; init; }
    public int RoundsLost { get; init; }
    public int DrawRounds { get; init; }
    public int TotalRoundsPlayed { get; init; }

    private GameResult(bool isSuccess, string? errorMessage = null) : base(isSuccess, errorMessage)
    {
    }

    public static GameResult Win(
        int playerScore,
        int roundsWon,
        int roundsLost,
        int drawRounds,
        int totalRoundsPlayed)
    {
        return new GameResult(true)
        {
            MatchResult = MatchResults.Win,
            PlayerScore = playerScore,
            RoundsWon = roundsWon,
            RoundsLost = roundsLost,
            DrawRounds = drawRounds,
            TotalRoundsPlayed = totalRoundsPlayed
        };
    }

    public static GameResult Loss(
        int playerScore,
        int roundsWon,
        int roundsLost,
        int drawRounds,
        int totalRoundsPlayed)
    {
        return new GameResult(true)
        {
            MatchResult = MatchResults.Loss,
            PlayerScore = playerScore,
            RoundsWon = roundsWon,
            RoundsLost = roundsLost,
            DrawRounds = drawRounds,
            TotalRoundsPlayed = totalRoundsPlayed
        };
    }

    public static GameResult Draw(
        int playerScore,
        int roundsWon,
        int roundsLost,
        int drawRounds,
        int totalRoundsPlayed)
    {
        return new GameResult(true)
        {
            MatchResult = MatchResults.Draw,
            PlayerScore = playerScore,
            RoundsWon = roundsWon,
            RoundsLost = roundsLost,
            DrawRounds = drawRounds,
            TotalRoundsPlayed = totalRoundsPlayed
        };
    }
}
