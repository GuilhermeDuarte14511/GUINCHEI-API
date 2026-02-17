using Guinchei.Application.Common.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Guinchei.Infrastructure.Eventing;

public sealed class InMemoryEventBus : IEventPublisher
{
    private readonly ILogger<InMemoryEventBus> _logger;
    private readonly IServiceProvider _serviceProvider;

    public InMemoryEventBus(ILogger<InMemoryEventBus> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    public async Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        var eventType = integrationEvent.GetType();
        var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);

        var handlers = _serviceProvider.GetServices(handlerType).ToArray();
        if (handlers.Length == 0)
        {
            _logger.LogDebug("Nenhum handler registrado para evento {EventType}.", eventType.Name);
            return;
        }

        _logger.LogDebug("Publicando evento {EventType} para {HandlerCount} handler(s).", eventType.Name, handlers.Length);

        foreach (var handler in handlers)
        {
            if (handler is null)
            {
                continue;
            }

            await HandleAsync(handler, integrationEvent, cancellationToken);
        }
    }

    private static Task HandleAsync(object handler, IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        return ((dynamic)handler).HandleAsync((dynamic)integrationEvent, cancellationToken);
    }
}
