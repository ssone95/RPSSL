using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Models.Game.Persistence;

public record RoundResolutionDto(
    int RoundId,
    bool IsDraw,
    DateTime ResolvedAt,
    IReadOnlyDictionary<int, RoundResults> PlayerResults,
    IReadOnlyDictionary<int, short> PlayerPoints,
    IReadOnlyDictionary<int, Move?> PlayerMoveChoices,
    IReadOnlyDictionary<int, int> PlayerCumulativeScores);

public record GameCompletionDto(
    int GameId,
    bool IsDraw,
    IReadOnlyDictionary<int, MatchResults> PlayerMatchResults,
    IReadOnlyDictionary<int, Guid> PlayerGuids,
    IReadOnlyDictionary<int, int> PlayerTotalScores);

