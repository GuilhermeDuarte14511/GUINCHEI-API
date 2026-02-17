using Guinchei.Domain.Drivers;
using NetTopologySuite.Geometries;

namespace Guinchei.Application.Common.Interfaces;

public interface IDriverRepository
{
    Task<Driver?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<Driver> EnsureCreatedAsync(Guid accountId, double serviceRadiusKm, CancellationToken cancellationToken);

    Task SetOnlineAsync(Guid accountId, bool isOnline, CancellationToken cancellationToken);

    Task UpdateApprovalStatusAsync(Guid accountId, DriverApprovalStatus status, CancellationToken cancellationToken);

    Task UpsertLocationAsync(Guid accountId, Point location, DateTimeOffset seenAt, CancellationToken cancellationToken);

    Task AddVehicleAsync(DriverVehicle vehicle, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<DriverVehicle>> ListVehiclesAsync(Guid accountId, CancellationToken cancellationToken);

    Task RegisterRatingAsync(Guid accountId, int score, DateTimeOffset now, CancellationToken cancellationToken);
}

