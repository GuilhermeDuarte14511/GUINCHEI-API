namespace Guinchei.Api.Security;

public sealed class RateLimitingOptions
{
    public DriverLocationRateLimitingOptions DriverLocation { get; init; } = new();

    public RiderCreateRideRateLimitingOptions RiderCreateRide { get; init; } = new();
}

public sealed class DriverLocationRateLimitingOptions
{
    public int PermitLimit { get; init; } = 1;

    public int WindowSeconds { get; init; } = 5;
}

public sealed class RiderCreateRideRateLimitingOptions
{
    public int PermitLimit { get; init; } = 3;

    public int WindowSeconds { get; init; } = 60;
}
