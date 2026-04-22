namespace RPSSL.Infrastructure.Abstractions.Common;

public interface IConnectionRegistry
{
    void Register(string connectionId, int gameId, int playerId);
    void Unregister(string connectionId);
    IReadOnlyList<(int GameId, int PlayerId)> GetEntries(string connectionId);
}

