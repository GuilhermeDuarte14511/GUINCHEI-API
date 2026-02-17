namespace Guinchei.Domain.Pricing;

public sealed class PricingModifier
{
    public Guid Id { get; private set; }

    public Guid RegionId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public ModifierType Type { get; private set; }

    public long? AmountCents { get; private set; }

    public decimal? Percent { get; private set; }

    public int Priority { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset? EffectiveTo { get; private set; }

    private PricingModifier()
    {
    }

    public PricingModifier(
        Guid id,
        Guid regionId,
        string code,
        ModifierType type,
        long? amountCents,
        decimal? percent,
        int priority,
        DateTimeOffset effectiveFrom)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        if (priority < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        if (type == ModifierType.Fixed && (!amountCents.HasValue || amountCents.Value == 0))
        {
            throw new ArgumentException("Amount cents is required for fixed modifier.", nameof(amountCents));
        }

        if (type == ModifierType.Percent && (!percent.HasValue || percent.Value == 0))
        {
            throw new ArgumentException("Percent is required for percent modifier.", nameof(percent));
        }

        Id = id;
        RegionId = regionId;
        Code = code.Trim().ToUpperInvariant();
        Type = type;
        AmountCents = amountCents;
        Percent = percent;
        Priority = priority;
        EffectiveFrom = effectiveFrom;
        IsActive = true;
    }

    public void Disable(DateTimeOffset effectiveTo)
    {
        IsActive = false;
        EffectiveTo = effectiveTo;
    }
}
