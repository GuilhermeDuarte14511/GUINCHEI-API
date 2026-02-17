using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Riders;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Repositories;

public sealed class RiderRepository : IRiderRepository
{
    private readonly GuincheiDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RiderRepository(GuincheiDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Rider?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return await _dbContext.Riders.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken);
    }

    public async Task<Rider> EnsureCreatedAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var rider = await _dbContext.Riders.SingleOrDefaultAsync(entity => entity.AccountId == accountId, cancellationToken);
        if (rider is not null)
        {
            return rider;
        }

        rider = new Rider(accountId, null, _dateTimeProvider.UtcNow);
        await _dbContext.Riders.AddAsync(rider, cancellationToken);
        return rider;
    }

    public Task UpdateAsync(Rider rider, CancellationToken cancellationToken)
    {
        _dbContext.Riders.Update(rider);
        return Task.CompletedTask;
    }
}
