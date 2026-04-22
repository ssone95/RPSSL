using RPSSL.Infrastructure.Abstractions.Game;

namespace RPSSL.Application.Services;

public class SystemGameClock : IGameClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

