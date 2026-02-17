using Guinchei.Domain.Common;

namespace Guinchei.Domain.Riders;

public sealed class Rider : AggregateRoot
{
    public Guid AccountId { get; private set; }

    public Guid? DefaultRegionId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Rider()
    {
    }

    public Rider(Guid accountId, Guid? defaultRegionId, DateTimeOffset now)
    {
        AccountId = accountId;
        DefaultRegionId = defaultRegionId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetDefaultRegion(Guid? regionId, DateTimeOffset now)
    {
        DefaultRegionId = regionId;
        UpdatedAt = now;
    }
}
