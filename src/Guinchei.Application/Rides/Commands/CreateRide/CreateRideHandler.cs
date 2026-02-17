using FluentValidation;
using System.Globalization;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Dispatch;
using Guinchei.Application.Rides.Commands.EstimateRide;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Dispatch;
using Guinchei.Domain.Rides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Guinchei.Application.Rides.Commands.CreateRide;

public sealed class CreateRideHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDriverGeoQuery _driverGeoQuery;
    private readonly DispatchOptions _dispatchOptions;
    private readonly IEventPublisher _eventPublisher;
    private readonly EstimateRideHandler _estimateRideHandler;
    private readonly ILogger<CreateRideHandler> _logger;
    private readonly IRideMetrics _rideMetrics;
    private readonly IRideRepository _rideRepository;
    private readonly IRiderRepository _riderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateRideCommand> _validator;

    public CreateRideHandler(
        IDateTimeProvider dateTimeProvider,
        IDriverGeoQuery driverGeoQuery,
        IOptions<DispatchOptions> dispatchOptions,
        IEventPublisher eventPublisher,
        EstimateRideHandler estimateRideHandler,
        ILogger<CreateRideHandler> logger,
        IRideMetrics rideMetrics,
        IRideRepository rideRepository,
        IRiderRepository riderRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateRideCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _driverGeoQuery = driverGeoQuery;
        _dispatchOptions = dispatchOptions.Value;
        _eventPublisher = eventPublisher;
        _estimateRideHandler = estimateRideHandler;
        _logger = logger;
        _rideMetrics = rideMetrics;
        _rideRepository = rideRepository;
        _riderRepository = riderRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CreateRideResult> ExecuteAsync(CreateRideCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        using var scope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["RiderAccountId"] = command.RiderAccountId
        });

        await _riderRepository.EnsureCreatedAsync(command.RiderAccountId, cancellationToken);

        var estimateResult = await _estimateRideHandler.ExecuteAsync(
            new EstimateRideCommand(
                command.OriginLatitude,
                command.OriginLongitude,
                command.DestinationLatitude,
                command.DestinationLongitude,
                command.ServiceTypeCode,
                command.RegionCode,
                command.SurgeMultiplier,
                command.ModifierCodes),
            cancellationToken);

        var now = _dateTimeProvider.UtcNow;
        var origin = new GeoPoint(command.OriginLatitude, command.OriginLongitude);

        var ride = Ride.Create(
            Guid.NewGuid(),
            command.RiderAccountId,
            estimateResult.TowServiceTypeId,
            estimateResult.RegionId,
            origin,
            new GeoPoint(command.DestinationLatitude, command.DestinationLongitude),
            estimateResult.DistanceKm,
            estimateResult.DurationMinutes,
            estimateResult.EstimatedPriceCents,
            estimateResult.PricingVersion,
            estimateResult.Breakdown.ToJson(),
            now);

        await _rideRepository.AddAsync(ride, cancellationToken);
        await _rideRepository.AddStatusHistoryAsync(
            new RideStatusHistory(Guid.NewGuid(), ride.Id, RideStatus.Created, "Ride created", ride.RiderAccountId, now),
            cancellationToken);

        ride.StartDispatch(now);
        await _rideRepository.AddStatusHistoryAsync(
            new RideStatusHistory(Guid.NewGuid(), ride.Id, RideStatus.Dispatching, "Dispatch started", null, now),
            cancellationToken);

        var initialRadius = _dispatchOptions.AttemptRadiiMeters.FirstOrDefault();
        if (initialRadius <= 0)
        {
            throw new InvalidOperationException("DispatchOptions.AttemptRadiiMeters must contain at least one positive value.");
        }

        var dispatch = await _rideRepository.GetDispatchByAttemptAsync(ride.Id, 1, cancellationToken)
            ?? new RideDispatch(Guid.NewGuid(), ride.Id, 1, initialRadius, now);

        await _rideRepository.AddDispatchAsync(dispatch, cancellationToken);

        var candidates = await _driverGeoQuery.FindNearestDriversAsync(
            origin.ToPoint(),
            initialRadius,
            _dispatchOptions.CandidateLimit,
            estimateResult.TowServiceTypeId,
            null,
            cancellationToken);

        var targets = candidates
            .Select(candidate => new RideDispatchTarget(
                Guid.NewGuid(),
                ride.Id,
                dispatch.Id,
                candidate.DriverAccountId,
                candidate.DistanceMeters,
                now))
            .ToArray();

        var createdTargets = await _rideRepository.AddDispatchTargetsAsync(targets, cancellationToken);

        ride.SetAwaitingDriverAccept(now);
        await _rideRepository.AddStatusHistoryAsync(
            new RideStatusHistory(Guid.NewGuid(), ride.Id, RideStatus.AwaitingDriverAccept, "Waiting driver acceptance", null, now),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventPublisher.PublishAsync(
            new RideCreatedIntegrationEvent(
                ride.Id,
                ride.RiderAccountId,
                ride.Status,
                ride.EstimatedDistanceKm,
                ride.EstimatedDurationMinutes,
                ride.EstimatedPriceCents,
                ride.PricingVersion,
                now),
            cancellationToken);

        foreach (var target in createdTargets)
        {
            var expiresAt = now.AddSeconds(ResolveTimeoutSeconds(dispatch.AttemptNumber));

            await _eventPublisher.PublishAsync(
                new RideOfferedIntegrationEvent(
                    ride.Id,
                    dispatch.Id,
                    dispatch.AttemptNumber,
                    dispatch.RadiusMeters,
                    ride.RiderAccountId,
                    target.DriverAccountId,
                    target.DistanceMeters,
                    ride.EstimatedPriceCents,
                    expiresAt,
                    FormatLocation(ride.OriginPoint.Y, ride.OriginPoint.X),
                    FormatLocation(ride.DestinationPoint.Y, ride.DestinationPoint.X),
                    now),
                cancellationToken);
        }

        _rideMetrics.IncrementRideCreated(ride.Id, ride.RiderAccountId);
        _logger.LogInformation(
            "AUDIT {AuditEvent} RideId {RideId} RiderAccountId {RiderAccountId} Candidates {CandidateCount} PricingVersion {PricingVersion} EstimatedPriceCents {EstimatedPriceCents}",
            "ride_created",
            ride.Id,
            ride.RiderAccountId,
            createdTargets.Count,
            ride.PricingVersion,
            ride.EstimatedPriceCents);

        return new CreateRideResult(ride.Id, ride.Status, ride.EstimatedPriceCents, createdTargets.Count);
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

    private static string FormatLocation(double latitude, double longitude)
    {
        return $"{latitude.ToString("F6", CultureInfo.InvariantCulture)},{longitude.ToString("F6", CultureInfo.InvariantCulture)}";
    }
}
