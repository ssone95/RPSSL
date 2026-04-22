namespace RPSSL.Infrastructure.Abstractions.Game;

public interface IGameClock
{
    DateTime UtcNow { get; }
}

