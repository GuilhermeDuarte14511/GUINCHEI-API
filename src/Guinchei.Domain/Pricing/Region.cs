namespace Guinchei.Domain.Pricing;

public sealed class Region
{
    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public bool IsDefault { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private Region()
    {
    }

    public Region(Guid id, string code, string name, bool isDefault, DateTimeOffset createdAt)
    {
        Id = id;
        Code = Normalize(code, nameof(code));
        Name = Normalize(name, nameof(name));
        IsDefault = isDefault;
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
