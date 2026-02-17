using Dapper;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Repositories;

public sealed class RideRepository : IRideRepository
{
    private static readonly RideStatus[] ActiveRideStatuses =
    [
        RideStatus.Created,
        RideStatus.Dispatching,
        RideStatus.AwaitingDriverAccept,
        RideStatus.Accepted,
        RideStatus.OnTheWay,
        RideStatus.Arrived,
        RideStatus.InService
    ];

    private readonly GuincheiDbContext _dbContext;

    public RideRepository(GuincheiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Ride?> GetByIdAsync(Guid rideId, CancellationToken cancellationToken)
    {
        return await _dbContext.Rides.SingleOrDefaultAsync(entity => entity.Id == rideId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Ride>> ListActiveRidesAsync(int limit, CancellationToken cancellationToken)
    {
        return await _dbContext.Rides
            .Where(entity => ActiveRideStatuses.Contains(entity.Status))
            .OrderByDescending(entity => entity.CreatedAt)
            .Take(limit)
            .ToArrayAsync(cancellationToken);
    }

    public async Task AddAsync(Ride ride, CancellationToken cancellationToken)
    {
        await _dbContext.Rides.AddAsync(ride, cancellationToken);
    }

    public Task UpdateAsync(Ride ride, CancellationToken cancellationToken)
    {
        _dbContext.Rides.Update(ride);
        return Task.CompletedTask;
    }

    public async Task<bool> TryAcceptRideAsync(Guid rideId, Guid driverAccountId, CancellationToken cancellationToken)
    {
        const string sql = @"
UPDATE rides
   SET driver_account_id = @DriverAccountId,
       status = @AcceptedStatus,
       accepted_at = now(),
       updated_at = now()
 WHERE id = @RideId
   AND driver_account_id IS NULL
   AND status IN (@DispatchingStatus, @AwaitingStatus)
   AND EXISTS (
       SELECT 1
         FROM drivers driver
        WHERE driver.account_id = @DriverAccountId
          AND driver.approval_status = @ApprovedDriverStatus
          AND driver.is_online = true)
RETURNING id;";

        const string historySql = @"
INSERT INTO ride_status_history (id, ride_id, status, reason, changed_by_account_id, created_at)
VALUES (@Id, @RideId, @Status, @Reason, @ChangedByAccountId, now());";

        const string acceptTargetSql = @"
UPDATE ride_dispatch_targets target
   SET status = @AcceptedStatus,
       responded_at = now()
 WHERE target.ride_id = @RideId
   AND target.driver_account_id = @DriverAccountId
   AND target.status = @PendingStatus;";

        const string skipOtherTargetsSql = @"
UPDATE ride_dispatch_targets target
   SET status = @SkippedStatus,
       responded_at = now()
 WHERE target.ride_id = @RideId
   AND target.driver_account_id <> @DriverAccountId
   AND target.status = @PendingStatus;";

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var acceptedRideId = await connection.ExecuteScalarAsync<Guid?>(
            new CommandDefinition(
                sql,
                new
                {
                    RideId = rideId,
                    DriverAccountId = driverAccountId,
                    AcceptedStatus = (int)RideStatus.Accepted,
                    DispatchingStatus = (int)RideStatus.Dispatching,
                    AwaitingStatus = (int)RideStatus.AwaitingDriverAccept,
                    ApprovedDriverStatus = (int)DriverApprovalStatus.Approved
                },
                transaction,
                cancellationToken: cancellationToken));

        if (!acceptedRideId.HasValue)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                historySql,
                new
                {
                    Id = Guid.NewGuid(),
                    RideId = rideId,
                    Status = (int)RideStatus.Accepted,
                    Reason = "Ride accepted by driver",
                    ChangedByAccountId = driverAccountId
                },
                transaction,
                cancellationToken: cancellationToken));

        await connection.ExecuteAsync(
            new CommandDefinition(
                acceptTargetSql,
                new
                {
                    RideId = rideId,
                    DriverAccountId = driverAccountId,
                    AcceptedStatus = (int)RideDispatchTargetStatus.Accepted,
                    PendingStatus = (int)RideDispatchTargetStatus.Pending
                },
                transaction,
                cancellationToken: cancellationToken));

        await connection.ExecuteAsync(
            new CommandDefinition(
                skipOtherTargetsSql,
                new
                {
                    RideId = rideId,
                    DriverAccountId = driverAccountId,
                    SkippedStatus = (int)RideDispatchTargetStatus.Skipped,
                    PendingStatus = (int)RideDispatchTargetStatus.Pending
                },
                transaction,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        _dbContext.ChangeTracker.Clear();

        return true;
    }

    public async Task<bool> TryDeclineRideAsync(Guid rideId, Guid driverAccountId, string reason, CancellationToken cancellationToken)
    {
        const string declineSql = @"
WITH declined AS (
    UPDATE ride_dispatch_targets target
       SET status = @RejectedStatus,
           responded_at = now()
      FROM rides ride
     WHERE ride.id = @RideId
       AND target.ride_id = @RideId
       AND ride.status IN (@DispatchingStatus, @AwaitingStatus)
       AND target.driver_account_id = @DriverAccountId
       AND target.status = @PendingStatus
    RETURNING target.id
)
SELECT id FROM declined LIMIT 1;";

        const string historySql = @"
INSERT INTO ride_status_history (id, ride_id, status, reason, changed_by_account_id, created_at)
VALUES (@Id, @RideId, @Status, @Reason, @ChangedByAccountId, now());";

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var declinedTargetId = await connection.ExecuteScalarAsync<Guid?>(
            new CommandDefinition(
                declineSql,
                new
                {
                    RideId = rideId,
                    DriverAccountId = driverAccountId,
                    RejectedStatus = (int)RideDispatchTargetStatus.Rejected,
                    PendingStatus = (int)RideDispatchTargetStatus.Pending,
                    DispatchingStatus = (int)RideStatus.Dispatching,
                    AwaitingStatus = (int)RideStatus.AwaitingDriverAccept
                },
                transaction,
                cancellationToken: cancellationToken));

        if (!declinedTargetId.HasValue)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                historySql,
                new
                {
                    Id = Guid.NewGuid(),
                    RideId = rideId,
                    Status = (int)RideStatus.AwaitingDriverAccept,
                    Reason = reason,
                    ChangedByAccountId = driverAccountId
                },
                transaction,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        _dbContext.ChangeTracker.Clear();

        return true;
    }

    public async Task<bool> TryExpireRideAsync(Guid rideId, string reason, CancellationToken cancellationToken)
    {
        const string sql = @"
UPDATE rides
   SET status = @ExpiredStatus,
       expired_at = now(),
       updated_at = now()
 WHERE id = @RideId
   AND status = @AwaitingStatus
RETURNING id;";

        const string historySql = @"
INSERT INTO ride_status_history (id, ride_id, status, reason, changed_by_account_id, created_at)
VALUES (@Id, @RideId, @Status, @Reason, NULL, now());";

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var expiredRideId = await connection.ExecuteScalarAsync<Guid?>(
            new CommandDefinition(
                sql,
                new
                {
                    RideId = rideId,
                    ExpiredStatus = (int)RideStatus.Expired,
                    AwaitingStatus = (int)RideStatus.AwaitingDriverAccept
                },
                transaction,
                cancellationToken: cancellationToken));

        if (!expiredRideId.HasValue)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                historySql,
                new
                {
                    Id = Guid.NewGuid(),
                    RideId = rideId,
                    Status = (int)RideStatus.Expired,
                    Reason = reason
                },
                transaction,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        _dbContext.ChangeTracker.Clear();

        return true;
    }

    public async Task AddStatusHistoryAsync(RideStatusHistory history, CancellationToken cancellationToken)
    {
        await _dbContext.RideStatusHistories.AddAsync(history, cancellationToken);
    }

    public async Task AddDispatchAsync(RideDispatch dispatch, CancellationToken cancellationToken)
    {
        var existsInContext = _dbContext.RideDispatches.Local
            .Any(entity => entity.RideId == dispatch.RideId && entity.AttemptNumber == dispatch.AttemptNumber);

        if (existsInContext)
        {
            return;
        }

        var alreadyExists = await _dbContext.RideDispatches
            .AnyAsync(
                entity => entity.RideId == dispatch.RideId && entity.AttemptNumber == dispatch.AttemptNumber,
                cancellationToken);

        if (alreadyExists)
        {
            return;
        }

        await _dbContext.RideDispatches.AddAsync(dispatch, cancellationToken);
    }

    public async Task<IReadOnlyCollection<RideDispatchTarget>> AddDispatchTargetsAsync(
        IEnumerable<RideDispatchTarget> targets,
        CancellationToken cancellationToken)
    {
        var distinctTargets = targets
            .GroupBy(entity => (entity.RideId, entity.DriverAccountId))
            .Select(group => group.First())
            .ToArray();

        if (distinctTargets.Length == 0)
        {
            return [];
        }

        var rideIds = distinctTargets.Select(entity => entity.RideId).Distinct().ToArray();
        var driverIds = distinctTargets.Select(entity => entity.DriverAccountId).Distinct().ToArray();

        var existingKeys = await _dbContext.RideDispatchTargets
            .Where(entity => rideIds.Contains(entity.RideId))
            .Where(entity => driverIds.Contains(entity.DriverAccountId))
            .Select(entity => new ValueTuple<Guid, Guid>(entity.RideId, entity.DriverAccountId))
            .ToArrayAsync(cancellationToken);

        var existingKeySet = existingKeys.ToHashSet();

        foreach (var localTarget in _dbContext.RideDispatchTargets.Local)
        {
            existingKeySet.Add((localTarget.RideId, localTarget.DriverAccountId));
        }

        var newTargets = distinctTargets
            .Where(entity => !existingKeySet.Contains((entity.RideId, entity.DriverAccountId)))
            .ToArray();

        if (newTargets.Length == 0)
        {
            return [];
        }

        await _dbContext.RideDispatchTargets.AddRangeAsync(newTargets, cancellationToken);
        return newTargets;
    }

    public async Task<RideDispatch?> GetLatestDispatchAsync(Guid rideId, CancellationToken cancellationToken)
    {
        return await _dbContext.RideDispatches
            .Where(entity => entity.RideId == rideId)
            .OrderByDescending(entity => entity.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<RideDispatch?> GetDispatchByAttemptAsync(Guid rideId, int attemptNumber, CancellationToken cancellationToken)
    {
        return await _dbContext.RideDispatches
            .SingleOrDefaultAsync(
                entity => entity.RideId == rideId && entity.AttemptNumber == attemptNumber,
                cancellationToken);
    }

    public async Task MarkDispatchTargetsTimeoutAsync(Guid rideDispatchId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _dbContext.RideDispatchTargets
            .Where(entity => entity.RideDispatchId == rideDispatchId)
            .Where(entity => entity.Status == RideDispatchTargetStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(entity => entity.Status, RideDispatchTargetStatus.Timeout)
                    .SetProperty(entity => entity.RespondedAt, now),
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Ride>> GetAwaitingAcceptRidesAsync(int limit, CancellationToken cancellationToken)
    {
        return await _dbContext.Rides
            .Where(entity => entity.Status == RideStatus.AwaitingDriverAccept)
            .OrderBy(entity => entity.UpdatedAt)
            .Take(limit)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Guid>> ListNotifiedDriverIdsAsync(Guid rideId, CancellationToken cancellationToken)
    {
        return await _dbContext.RideDispatchTargets
            .Where(entity => entity.RideId == rideId)
            .Select(entity => entity.DriverAccountId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task<RidePayment?> GetPaymentByRideIdAsync(Guid rideId, CancellationToken cancellationToken)
    {
        return await _dbContext.RidePayments
            .SingleOrDefaultAsync(entity => entity.RideId == rideId, cancellationToken);
    }

    public async Task AddPaymentAsync(RidePayment payment, CancellationToken cancellationToken)
    {
        await _dbContext.RidePayments.AddAsync(payment, cancellationToken);
    }

    public Task UpdatePaymentAsync(RidePayment payment, CancellationToken cancellationToken)
    {
        _dbContext.RidePayments.Update(payment);
        return Task.CompletedTask;
    }

    public async Task AddRatingAsync(Rating rating, CancellationToken cancellationToken)
    {
        await _dbContext.Ratings.AddAsync(rating, cancellationToken);
    }

    public async Task<bool> HasRatingFromAccountAsync(Guid rideId, Guid fromAccountId, CancellationToken cancellationToken)
    {
        return await _dbContext.Ratings
            .AnyAsync(entity => entity.RideId == rideId && entity.FromAccountId == fromAccountId, cancellationToken);
    }
}
