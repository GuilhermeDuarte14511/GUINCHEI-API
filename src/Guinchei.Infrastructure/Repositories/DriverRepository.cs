using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Drivers;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Guinchei.Infrastructure.Repositories;

public sealed class DriverRepository : IDriverRepository
{
    private readonly GuincheiDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DriverRepository(GuincheiDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Driver?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return await _dbContext.Drivers.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken);
    }

    public async Task<Driver> EnsureCreatedAsync(Guid accountId, double serviceRadiusKm, CancellationToken cancellationToken)
    {
        var driver = await _dbContext.Drivers.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken);
        if (driver is not null)
        {
            return driver;
        }

        driver = new Driver(accountId, serviceRadiusKm, _dateTimeProvider.UtcNow);
        await _dbContext.Drivers.AddAsync(driver, cancellationToken);
        return driver;
    }

    public async Task SetOnlineAsync(Guid accountId, bool isOnline, CancellationToken cancellationToken)
    {
        var driver = await _dbContext.Drivers.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken)
                     ?? throw new KeyNotFoundException($"Driver '{accountId}' was not found.");

        driver.SetOnline(isOnline, _dateTimeProvider.UtcNow);
    }

    public async Task UpdateApprovalStatusAsync(Guid accountId, DriverApprovalStatus status, CancellationToken cancellationToken)
    {
        var driver = await _dbContext.Drivers.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken)
                     ?? throw new KeyNotFoundException($"Driver '{accountId}' was not found.");

        driver.SetApprovalStatus(status, _dateTimeProvider.UtcNow);
    }

    public async Task UpsertLocationAsync(Guid accountId, Point location, DateTimeOffset seenAt, CancellationToken cancellationToken)
    {
        var currentLocation = await _dbContext.DriverLocations
            .SingleOrDefaultAsync(entity => entity.DriverAccountId == accountId, cancellationToken);

        var geoPoint = GeoPoint.FromPoint(location);

        if (currentLocation is null)
        {
            await _dbContext.DriverLocations.AddAsync(new DriverLocation(accountId, geoPoint, seenAt), cancellationToken);
            return;
        }

        currentLocation.UpdatePoint(geoPoint, seenAt);
    }

    public async Task AddVehicleAsync(DriverVehicle vehicle, CancellationToken cancellationToken)
    {
        await _dbContext.DriverVehicles.AddAsync(vehicle, cancellationToken);
    }

    public async Task<IReadOnlyCollection<DriverVehicle>> ListVehiclesAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return await _dbContext.DriverVehicles
            .Where(entity => entity.DriverAccountId == accountId)
            .OrderByDescending(entity => entity.IsPrimary)
            .ThenBy(entity => entity.CreatedAt)
            .ToArrayAsync(cancellationToken);
    }

    public async Task RegisterRatingAsync(Guid accountId, int score, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var driver = await _dbContext.Drivers.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken)
                     ?? throw new KeyNotFoundException($"Driver '{accountId}' was not found.");

        driver.RegisterRating(score, now);
    }
}
