using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Ratings;
using Guinchei.Domain.Rides;

namespace Guinchei.Application.Common.Interfaces;

public interface IRideRepository
{
    Task<Ride?> GetByIdAsync(Guid rideId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Ride>> ListActiveRidesAsync(int limit, CancellationToken cancellationToken);

    Task AddAsync(Ride ride, CancellationToken cancellationToken);

    Task UpdateAsync(Ride ride, CancellationToken cancellationToken);

    Task<bool> TryAcceptRideAsync(Guid rideId, Guid driverAccountId, CancellationToken cancellationToken);

    Task<bool> TryDeclineRideAsync(Guid rideId, Guid driverAccountId, string reason, CancellationToken cancellationToken);

    Task<bool> TryExpireRideAsync(Guid rideId, string reason, CancellationToken cancellationToken);

    Task AddStatusHistoryAsync(RideStatusHistory history, CancellationToken cancellationToken);

    Task AddDispatchAsync(RideDispatch dispatch, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<RideDispatchTarget>> AddDispatchTargetsAsync(
        IEnumerable<RideDispatchTarget> targets,
        CancellationToken cancellationToken);

    Task<RideDispatch?> GetLatestDispatchAsync(Guid rideId, CancellationToken cancellationToken);

    Task<RideDispatch?> GetDispatchByAttemptAsync(Guid rideId, int attemptNumber, CancellationToken cancellationToken);

    Task MarkDispatchTargetsTimeoutAsync(Guid rideDispatchId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Ride>> GetAwaitingAcceptRidesAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> ListNotifiedDriverIdsAsync(Guid rideId, CancellationToken cancellationToken);

    Task<RidePayment?> GetPaymentByRideIdAsync(Guid rideId, CancellationToken cancellationToken);

    Task AddPaymentAsync(RidePayment payment, CancellationToken cancellationToken);

    Task UpdatePaymentAsync(RidePayment payment, CancellationToken cancellationToken);

    Task AddRatingAsync(Rating rating, CancellationToken cancellationToken);

    Task<bool> HasRatingFromAccountAsync(Guid rideId, Guid fromAccountId, CancellationToken cancellationToken);
}

