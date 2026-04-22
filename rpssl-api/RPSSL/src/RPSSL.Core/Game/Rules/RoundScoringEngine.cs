using RPSSL.Core.Enums;
using RPSSL.Core.Game.Results;

namespace RPSSL.Core.Game.Rules;

public class RoundScoringEngine
{
    public int PointsPerWin { get; init; } = 2;
    public int PointsPerLoss { get; init; }
    public int PointsPerDraw { get; init; } = 1;

    public RoundStatScores ScoreRoundResults(RoundStats roundStats)
    {
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        if (roundStats?.Value == null)
        {
            throw new ArgumentException("RoundStats must contain at least one RoundResult.");
        }
        
        var perPlayerScores = roundStats.Value!
            .GroupBy(stat => stat.PlayerId)
            .Select(grp =>
            {
                var playerScore = grp
                    .Select(stat => GetTurnScore(stat.Result))
                    .Sum();
                
                return RoundStatScoreEntry.Create(grp.Key, playerScore);
            }).ToList();
        
        return RoundStatScores.Create(roundStats.GameId, roundStats.RoundId, perPlayerScores);
    }

    private int GetTurnScore(RoundResults roundResult)
    {
        return roundResult switch
        {
            RoundResults.Draw => PointsPerDraw,
            RoundResults.Win => PointsPerWin,
            RoundResults.Loss => PointsPerLoss,
            _ => throw new ArgumentOutOfRangeException(nameof(roundResult), $"Unexpected round result: {roundResult}")
        };
    }
}