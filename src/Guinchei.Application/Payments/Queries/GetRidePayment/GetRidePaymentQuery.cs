namespace Guinchei.Application.Payments.Queries.GetRidePayment;

public sealed record GetRidePaymentQuery(Guid RideId, Guid RequestedByAccountId);
