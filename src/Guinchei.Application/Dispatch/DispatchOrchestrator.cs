using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Rides.Events;
using System.Globalization;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Rides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Guinchei.Application.Dispatch;

public sealed class DispatchOrchestrator : IDispatchOrchestrator
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDriverGeoQuery _driverGeoQuery;
    private readonly DispatchOptions _dispatchOptions;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<DispatchOrchestrator> _logger;
    private readonly IRideMetrics _rideMetrics;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DispatchOrchestrator(
        IDateTimeProvider dateTimeProvider,
        IDriverGeoQuery driverGeoQuery,
        IOptions<DispatchOptions> dispatchOptions,
        IEventPublisher eventPublisher,
        ILogger<DispatchOrchestrator> logger,
        IRideMetrics rideMetrics,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork)
    {
        _dateTimeProvider = dateTimeProvider;
        _driverGeoQuery = driverGeoQuery;
        _dispatchOptions = dispatchOptions.Value;
        _eventPublisher = eventPublisher;
        _logger = logger;
        _rideMetrics = rideMetrics;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> ProcessTimedOutRidesAsync(CancellationToken cancellationToken)
    {
        var now = _dateTimeProvider.UtcNow;
        var rides = await _rideRepository.GetAwaitingAcceptRidesAsync(_dispatchOptions.WorkerBatchSize, cancellationToken);

        var pendingEvents = new List<IIntegrationEvent>();
        var processed = 0;

        foreach (var ride in rides)
        {
            using var scope = _logger.BeginScope(new Dictionary<string, object?>
            {
                ["RideId"] = ride.Id,
                ["RiderAccountId"] = ride.RiderAccountId,
                ["DriverAccountId"] = ride.DriverAccountId
            });

            var latestDispatch = await _rideRepository.GetLatestDispatchAsync(ride.Id, cancellationToken);
            if (latestDispatch is null)
            {
                _logger.LogWarning("Ride is awaiting driver accept but has no dispatch attempt recorded.");
                continue;
            }

            if (ShouldExpireByTotalTimeout(ride, now))
            {
                await _rideRepository.MarkDispatchTargetsTimeoutAsync(latestDispatch.Id, now, cancellationToken);
                latestDispatch.MarkCompleted(now);

                var reason = $"Dispatch total timeout exceeded ({_dispatchOptions.MaxRideAwaitingSeconds}s)";
                var expiredByTotalTimeout = await _rideRepository.TryExpireRideAsync(ride.Id, reason, cancellationToken);
                if (expiredByTotalTimeout)
                {
                    _rideMetrics.IncrementRideExpired(ride.Id);
                    pendingEvents.Add(
                        new RideExpiredIntegrationEvent(
                            ride.Id,
                            ride.RiderAccountId,
                            reason,
                            RideStatus.Expired,
                            now,
                            now));

                    processed += 1;
                    _logger.LogInformation(
                        "Ride expired by total timeout. Attempt: {AttemptNumber}, MaxRideAwaitingSeconds: {MaxRideAwaitingSeconds}",
                        latestDispatch.AttemptNumber,
                        _dispatchOptions.MaxRideAwaitingSeconds);
                }

                continue;
            }

            var attemptTimeoutSeconds = ResolveTimeoutSeconds(latestDispatch.AttemptNumber);
            var shouldProcessAttempt = latestDispatch.CreatedAt.AddSeconds(attemptTimeoutSeconds) <= now;
            if (!shouldProcessAttempt)
            {
                continue;
            }

            await _rideRepository.MarkDispatchTargetsTimeoutAsync(latestDispatch.Id, now, cancellationToken);
            latestDispatch.MarkCompleted(now);

            if (latestDispatch.AttemptNumber >= _dispatchOptions.MaxAttempts)
            {
                var expired = await _rideRepository.TryExpireRideAsync(ride.Id, "Dispatch attempts exhausted", cancellationToken);
                if (expired)
                {
                    _rideMetrics.IncrementRideExpired(ride.Id);
                    pendingEvents.Add(
                        new RideExpiredIntegrationEvent(
                            ride.Id,
                            ride.RiderAccountId,
                            "Dispatch attempts exhausted",
                            RideStatus.Expired,
                            now,
                            now));

                    processed += 1;
                    _logger.LogInformation("Ride expired after reaching max dispatch attempts.");
                }

                continue;
            }

            var nextAttempt = latestDispatch.AttemptNumber + 1;
            var radiusMeters = ResolveRadiusMeters(nextAttempt);
            var nextAttemptTimeoutSeconds = ResolveTimeoutSeconds(nextAttempt);

            var newDispatch = await _rideRepository.GetDispatchByAttemptAsync(ride.Id, nextAttempt, cancellationToken)
                ?? new RideDispatch(Guid.NewGuid(), ride.Id, nextAttempt, radiusMeters, now);

            await _rideRepository.AddDispatchAsync(newDispatch, cancellationToken);

            var originPoint = new GeoPoint(ride.OriginPoint.Y, ride.OriginPoint.X).ToPoint();
            var notifiedDriverIds = await _rideRepository.ListNotifiedDriverIdsAsync(ride.Id, cancellationToken);

            var candidates = await _driverGeoQuery.FindNearestDriversAsync(
                originPoint,
                radiusMeters,
                _dispatchOptions.CandidateLimit,
                ride.TowServiceTypeId,
                notifiedDriverIds,
                cancellationToken);

            var targets = candidates
                .Select(candidate => new RideDispatchTarget(
                    Guid.NewGuid(),
                    ride.Id,
                    newDispatch.Id,
                    candidate.DriverAccountId,
                    candidate.DistanceMeters,
                    now))
                .ToArray();

            var createdTargets = await _rideRepository.AddDispatchTargetsAsync(targets, cancellationToken);
            if (createdTargets.Count > 0)
            {
                foreach (var target in createdTargets)
                {
                    pendingEvents.Add(
                        new RideOfferedIntegrationEvent(
                            ride.Id,
                            newDispatch.Id,
                            newDispatch.AttemptNumber,
                            newDispatch.RadiusMeters,
                            ride.RiderAccountId,
                            target.DriverAccountId,
                            target.DistanceMeters,
                            ride.EstimatedPriceCents,
                            now.AddSeconds(nextAttemptTimeoutSeconds),
                            FormatLocation(ride.OriginPoint.Y, ride.OriginPoint.X),
                            FormatLocation(ride.DestinationPoint.Y, ride.DestinationPoint.X),
                            now));
                }
            }

            ride.RefreshAwaitingDriverAccept(now);

            await _rideRepository.AddStatusHistoryAsync(
                new RideStatusHistory(
                    Guid.NewGuid(),
                    ride.Id,
                    RideStatus.AwaitingDriverAccept,
                    $"Dispatch retry attempt {nextAttempt} with radius {radiusMeters:0}m and timeout {nextAttemptTimeoutSeconds}s",
                    null,
                    now),
                cancellationToken);

            processed += 1;
            _logger.LogInformation(
                "Dispatch retried. Attempt: {AttemptNumber}, RadiusMeters: {RadiusMeters}, CandidateCount: {CandidateCount}, ExcludedDrivers: {ExcludedDriversCount}.",
                nextAttempt,
                radiusMeters,
                createdTargets.Count,
                notifiedDriverIds.Count);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var integrationEvent in pendingEvents)
        {
            await _eventPublisher.PublishAsync(integrationEvent, cancellationToken);
        }

        return processed;
    }

    private double ResolveRadiusMeters(int attemptNumber)
    {
        if (_dispatchOptions.AttemptRadiiMeters.Count == 0)
        {
            throw new InvalidOperationException("DispatchOptions.AttemptRadiiMeters must contain at least one value.");
        }

        var radiusIndex = Math.Min(attemptNumber - 1, _dispatchOptions.AttemptRadiiMeters.Count - 1);
        return _dispatchOptions.AttemptRadiiMeters[radiusIndex];
    }

    private int ResolveTimeoutSeconds(int attemptNumber)
    {
        if (attemptNumber <= 1)
        {
            return _dispatchOptions.AwaitingAcceptTimeoutSeconds;
        }

        var multiplierPower = Math.Pow((double)_dispatchOptions.AttemptTimeoutBackoffMultiplier, attemptNumber - 1);
        var timeout = _dispatchOptions.AwaitingAcceptTimeoutSeconds * multiplierPower;

        return Math.Max((int)Math.Round(timeout, MidpointRounding.AwayFromZero), _dispatchOptions.AwaitingAcceptTimeoutSeconds);
    }

    private bool ShouldExpireByTotalTimeout(Ride ride, DateTimeOffset now)
    {
        if (_dispatchOptions.MaxRideAwaitingSeconds <= 0)
        {
            return false;
        }

        return ride.CreatedAt.AddSeconds(_dispatchOptions.MaxRideAwaitingSeconds) <= now;
    }

    private static string FormatLocation(double latitude, double longitude)
    {
        return $"{latitude.ToString("F6", CultureInfo.InvariantCulture)},{longitude.ToString("F6", CultureInfo.InvariantCulture)}";
    }
}
