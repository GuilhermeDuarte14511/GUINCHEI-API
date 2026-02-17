namespace Guinchei.Domain.Devices;

public sealed class Device
{
    public Guid Id { get; private set; }

    public Guid AccountId { get; private set; }

    public string Platform { get; private set; } = string.Empty;

    public string PushToken { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Device()
    {
    }

    public Device(Guid id, Guid accountId, string platform, string pushToken, DateTimeOffset now)
    {
        Id = id;
        AccountId = accountId;
        Platform = Normalize(platform, nameof(platform));
        PushToken = Normalize(pushToken, nameof(pushToken));
        IsActive = true;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    private static string Normalize(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        return value.Trim();
    }
}
