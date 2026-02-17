namespace Guinchei.Domain.Pricing;

public sealed class PricingRule
{
    public Guid Id { get; private set; }

    public Guid RegionId { get; private set; }

    public Guid TowServiceTypeId { get; private set; }

    public PricingStrategyType StrategyType { get; private set; }

    public long StartFeeCents { get; private set; }

    public decimal IncludedKm { get; private set; }

    public decimal KmPerLiter { get; private set; }

    public decimal OperationalMultiplier { get; private set; }

    public long? FixedPerKmCents { get; private set; }

    public long? MinTotalCents { get; private set; }

    public long? MaxTotalCents { get; private set; }

    public decimal SurgeMin { get; private set; }

    public decimal SurgeMax { get; private set; }

    public bool IsActive { get; private set; }

    public int Version { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset? EffectiveTo { get; private set; }

    private PricingRule()
    {
    }

    public PricingRule(
        Guid id,
        Guid regionId,
        Guid towServiceTypeId,
        PricingStrategyType strategyType,
        long startFeeCents,
        decimal includedKm,
        decimal kmPerLiter,
        decimal operationalMultiplier,
        long? fixedPerKmCents,
        long? minTotalCents,
        long? maxTotalCents,
        decimal surgeMin,
        decimal surgeMax,
        int version,
        DateTimeOffset effectiveFrom)
    {
        if (startFeeCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startFeeCents));
        }

        if (includedKm < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(includedKm));
        }

        if (kmPerLiter <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(kmPerLiter));
        }

        if (operationalMultiplier <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(operationalMultiplier));
        }

        if (surgeMin <= 0 || surgeMax < surgeMin)
        {
            throw new ArgumentOutOfRangeException(nameof(surgeMin), "Surge bounds are invalid.");
        }

        if (strategyType == PricingStrategyType.FixedPerKm && (!fixedPerKmCents.HasValue || fixedPerKmCents <= 0))
        {
            throw new ArgumentException("Fixed per km cents is required for fixed strategy.", nameof(fixedPerKmCents));
        }

        if (version <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(version));
        }

        Id = id;
        RegionId = regionId;
        TowServiceTypeId = towServiceTypeId;
        StrategyType = strategyType;
        StartFeeCents = startFeeCents;
        IncludedKm = includedKm;
        KmPerLiter = kmPerLiter;
        OperationalMultiplier = operationalMultiplier;
        FixedPerKmCents = fixedPerKmCents;
        MinTotalCents = minTotalCents;
        MaxTotalCents = maxTotalCents;
        SurgeMin = surgeMin;
        SurgeMax = surgeMax;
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
