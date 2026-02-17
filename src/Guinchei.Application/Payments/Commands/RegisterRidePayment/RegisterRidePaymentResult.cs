using Guinchei.Application.Payments.Models;

namespace Guinchei.Application.Payments.Commands.RegisterRidePayment;

public sealed record RegisterRidePaymentResult(Guid RideId, RidePaymentDetails Payment);
