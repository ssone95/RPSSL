using RPSSL.Core.DTOs.Game;
using RPSSL.Core.Enums;
using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Services.Game;

public class LeaderboardFacadeService(
    ILeaderboardRepository leaderboardRepository,
    ILeaderboardAdminService leaderboardAdminService) : ILeaderboardFacadeService
{
    public async Task<IReadOnlyList<LeaderboardEntryResponseDto>> GetLeaderboardAsync(GameMode mode, int top, CancellationToken cancellationToken)
    {
        top = Math.Clamp(top, 1, 100);
        var entries = await leaderboardRepository.GetTopAsync(mode, top, cancellationToken);
        return entries
            .Select((entry, index) => new LeaderboardEntryResponseDto(
                index + 1,
                entry.PlayerGuid,
                entry.Username,
                entry.DisplayName,
                (GameMode)entry.GameMode,
                entry.TotalWins,
                entry.TotalLosses,
                entry.TotalDraws,
                entry.TotalPoints,
                entry.GamesPlayed))
            .ToList();
    }

    public async Task<IReadOnlyList<ScoreboardMatchResponseDto>> GetScoreboardAsync(GameMode mode, CancellationToken cancellationToken)
    {
        var matches = await leaderboardRepository.GetScoreboardAsync(mode, 10, cancellationToken);
        return matches
            .Select(match => new ScoreboardMatchResponseDto(
                match.GameGuid,
                match.Mode,
                match.CompletedAt,
                match.Result,
                match.WinnerPlayerGuid,
                match.Participants
                    .Select(participant => new ScoreboardParticipantResponseDto(
                        participant.PlayerGuid,
                        participant.Username,
                        participant.DisplayName,
                        participant.Seat,
                        participant.FinalScore,
                        participant.Result))
                    .ToList()))
            .ToList();
    }

    public Task ResetModeAsync(GameMode mode, string? reason, CancellationToken cancellationToken) =>
        leaderboardAdminService.ResetModeAsync(mode, reason, cancellationToken);
}
