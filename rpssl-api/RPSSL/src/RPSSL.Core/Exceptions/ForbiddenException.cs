using RPSSL.Core.DTOs.Game;

namespace RPSSL.Core.Exceptions;

public class ForbiddenException(string message) : Exception(message);

public class NotFoundException(string message) : Exception(message);

public class DomainException(string message) : Exception(message);

public class ConflictException(string code, string message) : DomainException(message)
{
    public string Code { get; } = code;
}

public class ActiveGameConflictException(ActiveGameDto activeGame)
    : ConflictException("active_game_exists", "Player already has an active or pending game.")
{
    public ActiveGameDto ActiveGame { get; } = activeGame;
}

public class PlayerSuspendedException(DateTime? suspendedUntil)
    : ForbiddenException("player_suspended")
{
    public DateTime? SuspendedUntil { get; } = suspendedUntil;
}

