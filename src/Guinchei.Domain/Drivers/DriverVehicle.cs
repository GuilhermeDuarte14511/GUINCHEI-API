namespace Guinchei.Domain.Drivers;

public sealed class DriverVehicle
{
    public Guid Id { get; private set; }

    public Guid DriverAccountId { get; private set; }

    public Guid TowServiceTypeId { get; private set; }

    public string Plate { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public bool IsPrimary { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private DriverVehicle()
    {
    }

    public DriverVehicle(Guid id, Guid driverAccountId, Guid towServiceTypeId, string plate, string model, bool isPrimary, DateTimeOffset createdAt)
    {
        Id = id;
        DriverAccountId = driverAccountId;
        TowServiceTypeId = towServiceTypeId;
        Plate = NormalizeValue(plate, nameof(plate));
        Model = NormalizeValue(model, nameof(model));
        IsPrimary = isPrimary;
        CreatedAt = createdAt;
    }

    private static string NormalizeValue(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        return value.Trim();
    }
}
