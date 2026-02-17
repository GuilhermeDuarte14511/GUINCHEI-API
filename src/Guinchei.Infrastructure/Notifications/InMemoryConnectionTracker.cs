using System.Collections.Concurrent;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Infrastructure.Notifications;

public sealed class InMemoryConnectionTracker : IConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> _accountConnections = new();
    private readonly ConcurrentDictionary<string, Guid> _connectionAccounts = new();

    public void TrackConnection(Guid accountId, string connectionId)
    {
        if (accountId == Guid.Empty || string.IsNullOrWhiteSpace(connectionId))
        {
            return;
        }

        _connectionAccounts[connectionId] = accountId;

        var connections = _accountConnections.GetOrAdd(accountId, _ => new ConcurrentDictionary<string, byte>());
        connections[connectionId] = 0;
    }

    public void RemoveConnection(string connectionId)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
        {
            return;
        }

        if (!_connectionAccounts.TryRemove(connectionId, out var accountId))
        {
            return;
        }

        if (!_accountConnections.TryGetValue(accountId, out var connections))
        {
            return;
        }

        connections.TryRemove(connectionId, out _);

        if (connections.IsEmpty)
        {
            _accountConnections.TryRemove(accountId, out _);
        }
    }

    public bool IsConnected(Guid accountId)
    {
        return _accountConnections.TryGetValue(accountId, out var connections) && !connections.IsEmpty;
    }
}
