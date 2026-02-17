using System.Text.Json;
using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Payments.Models;

namespace Guinchei.Application.Payments.Commands.RegisterRidePayment;

public sealed class RegisterRidePaymentHandler
{
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IRideRepository _rideRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegisterRidePaymentCommand> _validator;

    public RegisterRidePaymentHandler(
        IDateTimeProvider dateTimeProvider,
        IRideRepository rideRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegisterRidePaymentCommand> validator)
    {
        _dateTimeProvider = dateTimeProvider;
        _rideRepository = rideRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<RegisterRidePaymentResult> ExecuteAsync(RegisterRidePaymentCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var ride = await _rideRepository.GetByIdAsync(command.RideId, cancellationToken);
        if (ride is null)
        {
            throw new NotFoundException($"Ride '{command.RideId}' was not found.");
        }

        if (!ride.IsParticipant(command.RegisteredByAccountId))
        {
            throw new ForbiddenException("Only ride participants can register offline payments.");
        }

        var existingPayment = await _rideRepository.GetPaymentByRideIdAsync(command.RideId, cancellationToken);
        if (existingPayment is not null)
        {
            var existingResult = RidePaymentDetails.FromEntities(ride, existingPayment);
            return new RegisterRidePaymentResult(ride.Id, existingResult);
        }

        var now = _dateTimeProvider.UtcNow;
        var evidenceJson = SerializeEvidence(command.EvidenceUrls);
        var payment = ride.RegisterPayment(
            Guid.NewGuid(),
            command.Method,
            command.AmountCents,
            command.RegisteredByAccountId,
            command.Notes,
            evidenceJson,
            now);

        await _rideRepository.AddPaymentAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterRidePaymentResult(ride.Id, RidePaymentDetails.FromEntities(ride, payment));
    }

    private static string? SerializeEvidence(IReadOnlyCollection<string>? evidenceUrls)
    {
        if (evidenceUrls is null || evidenceUrls.Count == 0)
        {
            return null;
        }

        var payload = evidenceUrls
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (payload.Length == 0)
        {
            return null;
        }

        return JsonSerializer.Serialize(payload);
    }
}
