namespace Guinchei.Domain.Pricing;

public sealed class FuelPrice
{
    public Guid Id { get; private set; }

    public Guid RegionId { get; private set; }

    public FuelType FuelType { get; private set; }

    public long PriceCentsPerLiter { get; private set; }

    public bool IsActive { get; private set; }

    public int Version { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset? EffectiveTo { get; private set; }

    private FuelPrice()
    {
    }

    public FuelPrice(Guid id, Guid regionId, FuelType fuelType, long priceCentsPerLiter, int version, DateTimeOffset effectiveFrom)
    {
        if (priceCentsPerLiter <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceCentsPerLiter), "Fuel price must be positive.");
        }

        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "Version must be positive.");
        }

        Id = id;
        RegionId = regionId;
        FuelType = fuelType;
        PriceCentsPerLiter = priceCentsPerLiter;
        Version = version;
        EffectiveFrom = effectiveFrom;
        IsActive = true;
    }

    public void Disable(DateTimeOffset effectiveTo)
    {
        IsActive = false;
        EffectiveTo = effectiveTo;
    }
}
