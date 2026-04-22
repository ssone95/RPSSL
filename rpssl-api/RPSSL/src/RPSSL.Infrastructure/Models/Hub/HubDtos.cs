using RPSSL.Core.Enums;

namespace RPSSL.Infrastructure.Models.Hub;

public abstract class BaseHubDto
{
    public abstract string EventType { get; }
}

public class ParticipantDto(
    Guid PlayerGuid,
    string DisplayName,
    short Seat,
    bool IsConnected,
    int TotalScore,
    short RoundsWon,
    short RoundsLost,
    short RoundsDrawn,
    string MatchResult) : BaseHubDto
{
    public Guid PlayerGuid { get; } = PlayerGuid;
    public string DisplayName { get; } = DisplayName;
    public short Seat { get; } = Seat;
    public bool IsConnected { get; } = IsConnected;
    public int TotalScore { get; } = TotalScore;
    public short RoundsWon { get; } = RoundsWon;
    public short RoundsLost { get; } = RoundsLost;
    public short RoundsDrawn { get; } = RoundsDrawn;
    public string MatchResult { get; } = MatchResult;
    public override string EventType => "Participant";
}

public class LobbyStateDto(
    IReadOnlyList<ParticipantDto> Participants,
    int ExpectedPlayers,
    DateTime? LobbyDeadline) : BaseHubDto
{
    public IReadOnlyList<ParticipantDto> Participants { get; } = Participants;
    public int ExpectedPlayers { get; } = ExpectedPlayers;
    public DateTime? LobbyDeadline { get; } = LobbyDeadline;
    public override string EventType => "LobbyState";
}

public class GameStartedDto(
    Guid GameGuid,
    GameMode Mode,
    IReadOnlyList<ParticipantDto> Participants,
    int TotalRounds,
    RoundStartedDto FirstRound) : BaseHubDto
{
    public Guid GameGuid { get; } = GameGuid;
    public GameMode Mode { get; } = Mode;
    public IReadOnlyList<ParticipantDto> Participants { get; } = Participants;
    public int TotalRounds { get; } = TotalRounds;
    public RoundStartedDto FirstRound { get; } = FirstRound;
    public override string EventType => "GameStarted";
}

public class RoundStartedDto(
    short RoundNumber,
    DateTime DeadlineAt,
    IReadOnlyList<Guid> ConnectedPlayerGuids) : BaseHubDto
{
    public short RoundNumber { get; } = RoundNumber;
    public DateTime DeadlineAt { get; } = DeadlineAt;
    public IReadOnlyList<Guid> ConnectedPlayerGuids { get; } = ConnectedPlayerGuids;
    public override string EventType => "RoundStarted";
}

public class RoundScoreDto(Guid PlayerGuid, int CumulativeScore) : BaseHubDto
{
    public Guid PlayerGuid { get; } = PlayerGuid;
    public int CumulativeScore { get; } = CumulativeScore;
    public override string EventType => "RoundScore";
}

public class PlayerMoveResultDto(
    Guid PlayerGuid,
    string DisplayName,
    Move? Move,
    short PointsEarned,
    RoundResults RoundResult) : BaseHubDto
{
    public Guid PlayerGuid { get; } = PlayerGuid;
    public string DisplayName { get; } = DisplayName;
    public Move? Move { get; } = Move;
    public short PointsEarned { get; } = PointsEarned;
    public RoundResults RoundResult { get; } = RoundResult;
    public override string EventType => "PlayerMoveResult";
}

public class RoundResolvedDto(
    short RoundNumber,
    IReadOnlyList<PlayerMoveResultDto> Moves,
    IReadOnlyList<RoundScoreDto> Scores,
    DateTime ResolvedAtUtc,
    bool IsDraw) : BaseHubDto
{
    public short RoundNumber { get; } = RoundNumber;
    public IReadOnlyList<PlayerMoveResultDto> Moves { get; } = Moves;
    public IReadOnlyList<RoundScoreDto> Scores { get; } = Scores;
    public DateTime ResolvedAtUtc { get; } = ResolvedAtUtc;
    public bool IsDraw { get; } = IsDraw;
    public override string EventType => "RoundResolved";
}

public class ParticipantConnectionChangedDto(Guid PlayerGuid, bool Connected) : BaseHubDto
{
    public Guid PlayerGuid { get; } = PlayerGuid;
    public bool Connected { get; } = Connected;
    public override string EventType => "ParticipantConnectionChanged";
}

public class PlayerOutcomeDto(Guid PlayerGuid, MatchResults Result, int TotalScore) : BaseHubDto
{
    public Guid PlayerGuid { get; } = PlayerGuid;
    public MatchResults Result { get; } = Result;
    public int TotalScore { get; } = TotalScore;
    public override string EventType => "PlayerOutcome";
}

public class GameCompletedDto(
    IReadOnlyList<PlayerOutcomeDto> Outcomes,
    bool IsDraw) : BaseHubDto
{
    public IReadOnlyList<PlayerOutcomeDto> Outcomes { get; } = Outcomes;
    public bool IsDraw { get; } = IsDraw;
    public override string EventType => "GameCompleted";
}

public class GameAbortedDto(string Reason, bool StatsImpact) : BaseHubDto
{
    public string Reason { get; } = Reason;
    public bool StatsImpact { get; } = StatsImpact;
    public override string EventType => "GameAborted";
}

public class MoveAcknowledgedDto(short RoundNumber) : BaseHubDto
{
    public short RoundNumber { get; } = RoundNumber;
    public override string EventType => "MoveAcknowledged";
}
