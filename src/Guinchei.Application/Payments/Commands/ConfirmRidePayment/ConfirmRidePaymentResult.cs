using Guinchei.Application.Payments.Models;

namespace Guinchei.Application.Payments.Commands.ConfirmRidePayment;

public sealed record ConfirmRidePaymentResult(Guid RideId, RidePaymentDetails Payment);
