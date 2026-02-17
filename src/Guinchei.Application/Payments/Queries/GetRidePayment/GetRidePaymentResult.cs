using Guinchei.Application.Payments.Models;

namespace Guinchei.Application.Payments.Queries.GetRidePayment;

public sealed record GetRidePaymentResult(Guid RideId, RidePaymentDetails Payment);
