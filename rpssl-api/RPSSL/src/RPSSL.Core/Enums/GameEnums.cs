using System.ComponentModel;
using System.Text.Json.Serialization;

namespace RPSSL.Core.Enums;

public enum MatchResults
{
    Win,
    Loss,
    Draw
}

public enum RoundResults
{
    Win,
    Loss,
    Draw
}

[JsonConverter(typeof(JsonStringEnumConverter<GameMode>))]
public enum GameMode
{
    [Description("PVE")]
    Pve,
    Pvp,
    PvpMultiplayer
}

public enum GameStatus
{
    Pending = 1,
    Active = 2,
    Completed = 3,
    Aborted = 4
}

public enum RoundState
{
    WaitingForMoves = 1,
    Resolving = 2,
    Resolved = 3
}

public enum AbortReason
{
    LobbyTimeout = 1,
    HostLeft = 2,
    MassDisconnect = 3,
    Admin = 4,
    PlayerAbandoned = 5
}

[JsonConverter(typeof(JsonStringEnumConverter<Move>))]
public enum Move
{
    [Description("forfeit")]
    Forfeit = -1,
    [Description("none")]
    None = 0,
    [Description("rock")]
    Rock = 1,
    [Description("paper")]
    Paper,
    [Description("scissors")]
    Scissors,
    [Description("lizard")]
    Lizard,
    [Description("spock")]
    Spock
}
