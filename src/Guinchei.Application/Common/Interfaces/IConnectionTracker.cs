namespace Guinchei.Application.Common.Interfaces;

public interface IConnectionTracker
{
    void TrackConnection(Guid accountId, string connectionId);

    void RemoveConnection(string connectionId);

    bool IsConnected(Guid accountId);
}
