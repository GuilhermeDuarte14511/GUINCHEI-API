namespace Guinchei.Application.Payments.Commands.ConfirmRidePayment;

public sealed record ConfirmRidePaymentCommand(Guid RideId, Guid ConfirmedByAccountId);
