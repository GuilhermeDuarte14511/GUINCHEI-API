namespace Guinchei.Domain.Pricing;

public sealed class TowServiceType
{
    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public decimal DefaultKmPerLiter { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private TowServiceType()
    {
    }

    public TowServiceType(Guid id, string code, string name, decimal defaultKmPerLiter, DateTimeOffset createdAt)
    {
        if (defaultKmPerLiter <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultKmPerLiter), "Default km/l must be positive.");
        }

        Id = id;
        Code = Normalize(code, nameof(code));
        Name = Normalize(name, nameof(name));
        DefaultKmPerLiter = defaultKmPerLiter;
        CreatedAt = createdAt;
    }

    private static string Normalize(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        return value.Trim().ToUpperInvariant();
    }
}
