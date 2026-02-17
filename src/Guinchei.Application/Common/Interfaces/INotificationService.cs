using Guinchei.Application.Common.Models;

namespace Guinchei.Application.Common.Interfaces;

public interface INotificationService
{
    Task SendToAccountAsync(Guid accountId, NotificationMessage message, CancellationToken cancellationToken);

    Task SendToManyAsync(
        IReadOnlyCollection<Guid> accountIds,
        NotificationMessage message,
        CancellationToken cancellationToken);
}
