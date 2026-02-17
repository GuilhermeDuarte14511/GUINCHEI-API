namespace Guinchei.Domain.Common;

public abstract class DomainEvent
{
    protected DomainEvent()
    {
        EventId = Guid.NewGuid();
        OccurredAt = DateTimeOffset.UtcNow;
    }

    public Guid EventId { get; }

    public DateTimeOffset OccurredAt { get; }
}
