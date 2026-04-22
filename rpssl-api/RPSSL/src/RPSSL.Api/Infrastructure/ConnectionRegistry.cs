using System.Collections.Concurrent;
using RPSSL.Infrastructure.Abstractions.Common;

namespace RPSSL.Api.Infrastructure;

public class ConnectionRegistry : IConnectionRegistry
{
    private readonly ConcurrentDictionary<string, List<(int GameId, int PlayerId)>> _map = new();

    public void Register(string connectionId, int gameId, int playerId)
    {
        _map.GetOrAdd(connectionId, _ => []).Add((gameId, playerId));
    }

    public void Unregister(string connectionId)
    {
        _map.TryRemove(connectionId, out _);
    }

    public IReadOnlyList<(int GameId, int PlayerId)> GetEntries(string connectionId)
    {
        return _map.TryGetValue(connectionId, out var list) ? list.AsReadOnly() : [];
    }
}

