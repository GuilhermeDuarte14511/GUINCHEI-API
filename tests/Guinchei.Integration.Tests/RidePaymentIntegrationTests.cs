using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Guinchei.Application.Payments.Commands.RegisterRidePayment;
using Guinchei.Application.Payments.Queries.GetRidePayment;
using Guinchei.Domain.Common.ValueObjects;
using Guinchei.Domain.Payments;
using Guinchei.Domain.Rides;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Persistence.Seed;
using Guinchei.Infrastructure.Repositories;
using Guinchei.Infrastructure.Services;
using Guinchei.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Integration.Tests;

public sealed class RidePaymentIntegrationTests
{
    [Fact]
    public async Task RegisterAndGetPayment_ShouldPersistOfflinePaymentRecord()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();
            var now = DateTimeOffset.UtcNow;

            var rideId = Guid.NewGuid();
            await using (var setupContext = new GuincheiDbContext(options))
            {
                var ride = Ride.Create(
                    rideId,
                    SeedConstants.RiderAccountId,
                    SeedConstants.TowServiceLeveId,
                    SeedConstants.DefaultRegionId,
                    new GeoPoint(-23.5505, -46.6333),
                    new GeoPoint(-23.5609, -46.6551),
                    11.7m,
                    25,
                    58_000,
                    1,
                    "{}",
                    now);

                ride.StartDispatch(now.AddSeconds(1));
                ride.SetAwaitingDriverAccept(now.AddSeconds(2));
                ride.Accept(SeedConstants.DriverOneAccountId, now.AddSeconds(3));
                ride.SetOnTheWay(now.AddSeconds(4));
                ride.SetArrived(now.AddSeconds(5));
                ride.StartService(now.AddSeconds(6));
                ride.Finish(61_500, now.AddSeconds(7));

                await setupContext.Rides.AddAsync(ride);
                await setupContext.SaveChangesAsync();
            }

            RegisterRidePaymentResult registerResult;
            await using (var writeContext = new GuincheiDbContext(options))
            {
                var repository = new RideRepository(writeContext);
                var unitOfWork = new EfUnitOfWork(writeContext);
                var registerHandler = new RegisterRidePaymentHandler(
                    new SystemDateTimeProvider(),
                    repository,
                    unitOfWork,
                    new RegisterRidePaymentCommandValidator());

                registerResult = await registerHandler.ExecuteAsync(
                    new RegisterRidePaymentCommand(
                        rideId,
                        PaymentMethod.Pix,
                        61_500,
                        "Pagamento PIX offline confirmado no local",
                        ["https://cdn.guinchei.local/evidencias/recibo-ride.png"],
                        SeedConstants.DriverOneAccountId),
                    CancellationToken.None);
            }

            await using (var readContext = new GuincheiDbContext(options))
            {
                var repository = new RideRepository(readContext);
                var getHandler = new GetRidePaymentHandler(repository, new GetRidePaymentQueryValidator());

                var getResult = await getHandler.ExecuteAsync(
                    new GetRidePaymentQuery(rideId, SeedConstants.RiderAccountId),
                    CancellationToken.None);

                registerResult.Payment.PaymentId.Should().Be(getResult.Payment.PaymentId);
                getResult.Payment.Method.Should().Be(PaymentMethod.Pix);
                getResult.Payment.Status.Should().Be(PaymentStatus.Declared);
                getResult.Payment.AmountCents.Should().Be(61_500);
                getResult.Payment.FinalAmountCents.Should().Be(61_500);
                getResult.Payment.EvidenceJson.Should().Contain("recibo-ride.png");
            }

            await using (var assertionContext = new GuincheiDbContext(options))
            {
                var paymentRows = await assertionContext.RidePayments
                    .CountAsync(entity => entity.RideId == rideId);

                paymentRows.Should().Be(1);
            }
        }
        catch (Exception exception) when (PostgisIntegrationTestHelper.IsDockerUnavailable(exception))
        {
            return;
        }
        finally
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }
        }
    }
}
