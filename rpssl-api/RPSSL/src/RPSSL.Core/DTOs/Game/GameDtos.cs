using RPSSL.Core.Enums;

namespace RPSSL.Core.DTOs.Game;

public record UserDto(Guid UserGuid, string Username, string? Email, bool IsBanned);

public record PlayerDto(Guid PlayerGuid, string? DisplayName, string? Email, bool IsSuspended, DateTime? SuspendedUntil);

public record MeDto(UserDto User, PlayerDto? Player, ActiveGameDto? ActiveGame);

public record ActiveGameDto(Guid GameGuid, GameMode Mode, string Status, int TotalRounds, DateTime? StartedAt);

public record GameDto(Guid GameGuid, GameMode Mode, string Status, int TotalRounds, Guid? JoinToken, DateTime? LobbyDeadline, DateTime? StartedAt);

public record LobbyDto(Guid GameGuid, Guid JoinToken, string JoinUrl, DateTime LobbyDeadline);

public record JoinResultDto(GameDto? Game, LobbyDto? Lobby);

public record ParticipantStateDto(
    Guid PlayerGuid,
    string? DisplayName,
    short Seat,
    bool IsConnected,
    int TotalScore,
    short RoundsWon,
    short RoundsLost,
    short RoundsDrawn,
    string MatchResult);

public record CurrentRoundDto(short RoundNumber, DateTime DeadlineAt);

public record GameStateDto(
    Guid GameGuid,
    GameMode Mode,
    string Status,
    int TotalRounds,
    int ExpectedPlayers,
    Guid? JoinToken,
    string? JoinUrl,
    DateTime? LobbyDeadlineUtc,
    IReadOnlyList<ParticipantStateDto> Participants,
    CurrentRoundDto? CurrentRound);

public record LeaderboardEntryResponseDto(
    int Rank,
    Guid PlayerGuid,
    string Username,
    string? DisplayName,
    GameMode Mode,
    int TotalWins,
    int TotalLosses,
    int TotalDraws,
    int TotalPoints,
    int GamesPlayed);

public record ScoreboardParticipantDto(
    Guid PlayerGuid,
    string Username,
    string? DisplayName,
    short Seat,
    int FinalScore,
    string Result);

public record ScoreboardMatchDto(
    Guid GameGuid,
    GameMode Mode,
    DateTime CompletedAt,
    string Result,
    Guid? WinnerPlayerGuid,
    IReadOnlyList<ScoreboardParticipantDto> Participants);

public record ScoreboardParticipantResponseDto(
    Guid PlayerGuid,
    string Username,
    string? DisplayName,
    short Seat,
    int FinalScore,
    string Result);

public record ScoreboardMatchResponseDto(
    Guid GameGuid,
    GameMode Mode,
    DateTime CompletedAt,
    string Result,
    Guid? WinnerPlayerGuid,
    IReadOnlyList<ScoreboardParticipantResponseDto> Participants);
