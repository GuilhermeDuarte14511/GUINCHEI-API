using Guinchei.Domain.Rides;

namespace Guinchei.Application.Admin.Rides.Queries.ListActiveRides;

public sealed record ActiveRideDto(
    Guid Id,
    Guid RiderAccountId,
    Guid? DriverAccountId,
    RideStatus Status,
    long EstimatedPriceCents,
    long? FinalPriceCents,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset? ExpiredAt,
    string? CancellationReason)
{
    public static ActiveRideDto FromEntity(Ride ride)
    {
        return new ActiveRideDto(
            ride.Id,
            ride.RiderAccountId,
            ride.DriverAccountId,
            ride.Status,
            ride.EstimatedPriceCents,
            ride.FinalPriceCents,
            ride.CreatedAt,
            ride.UpdatedAt,
            ride.AcceptedAt,
            ride.ExpiredAt,
            ride.CancellationReason);
    }
}
