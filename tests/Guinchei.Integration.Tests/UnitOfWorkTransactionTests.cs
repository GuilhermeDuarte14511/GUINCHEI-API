using DotNet.Testcontainers.Containers;
using FluentAssertions;
using Guinchei.Domain.Identity;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Services;
using Guinchei.Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Integration.Tests;

public sealed class UnitOfWorkTransactionTests
{
    [Fact]
    public async Task SaveChangesAsync_ShouldRollbackAllChanges_WhenOneInsertFails()
    {
        IContainer? container = null;

        try
        {
            (container, var options) = await PostgisIntegrationTestHelper.StartDatabaseAsync();
            var now = DateTimeOffset.UtcNow;
            var duplicatedPhone = $"+5511{Random.Shared.Next(100000000, 999999999)}";
            var firstAccountId = Guid.NewGuid();
            var secondAccountId = Guid.NewGuid();

            await using (var context = new GuincheiDbContext(options))
            {
                var unitOfWork = new EfUnitOfWork(context);

                await context.Accounts.AddRangeAsync(
                    new Account(firstAccountId, "Teste UoW Um", duplicatedPhone, "uow-1@guinchei.local", now),
                    new Account(secondAccountId, "Teste UoW Dois", duplicatedPhone, "uow-2@guinchei.local", now));

                var action = () => unitOfWork.SaveChangesAsync(CancellationToken.None);
                await action.Should().ThrowAsync<DbUpdateException>();
            }

            await using (var assertionContext = new GuincheiDbContext(options))
            {
                var persistedDuplicatedPhoneCount = await assertionContext.Accounts
                    .CountAsync(entity => entity.Phone == duplicatedPhone);

                persistedDuplicatedPhoneCount.Should().Be(0);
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
