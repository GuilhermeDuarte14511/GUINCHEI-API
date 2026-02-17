namespace Guinchei.Application.Common.Events;

public interface IIntegrationEvent
{
    DateTimeOffset OccurredAt { get; }
}
