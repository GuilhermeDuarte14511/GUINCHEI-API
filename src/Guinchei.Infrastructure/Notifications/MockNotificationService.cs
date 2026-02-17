using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Microsoft.Extensions.Logging;

namespace Guinchei.Infrastructure.Notifications;

public sealed class MockNotificationService : INotificationService
{
    private readonly ILogger<MockNotificationService> _logger;

    public MockNotificationService(ILogger<MockNotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendToAccountAsync(Guid accountId, NotificationMessage message, CancellationToken cancellationToken)
    {
        return SendToManyAsync([accountId], message, cancellationToken);
    }

    public Task SendToManyAsync(
        IReadOnlyCollection<Guid> accountIds,
        NotificationMessage message,
        CancellationToken cancellationToken)
    {
        if (accountIds.Count == 0)
        {
            return Task.CompletedTask;
        }

        _logger.LogInformation(
            "Mock notification dispatched. Accounts: {AccountIds}, Title: {Title}, Body: {Body}, Data: {@Data}",
            accountIds,
            message.Title,
            message.Body,
            message.Data);

        return Task.CompletedTask;
    }
}
