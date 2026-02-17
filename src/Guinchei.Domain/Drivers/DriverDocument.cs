namespace Guinchei.Domain.Drivers;

public sealed class DriverDocument
{
    public Guid Id { get; private set; }

    public Guid DriverAccountId { get; private set; }

    public string DocumentType { get; private set; } = string.Empty;

    public string Url { get; private set; } = string.Empty;

    public bool IsVerified { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private DriverDocument()
    {
    }

    public DriverDocument(Guid id, Guid driverAccountId, string documentType, string url, DateTimeOffset createdAt)
    {
        Id = id;
        DriverAccountId = driverAccountId;
        DocumentType = Normalize(documentType, nameof(documentType));
        Url = Normalize(url, nameof(url));
        CreatedAt = createdAt;
    }

    public void Verify() => IsVerified = true;

    private static string Normalize(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        return value.Trim();
    }
}
