using Guinchei.Application.Common.Interfaces;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Services;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly GuincheiDbContext _dbContext;

    public EfUnitOfWork(GuincheiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (!_dbContext.ChangeTracker.HasChanges())
        {
            return 0;
        }

        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var affectedRows = await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return affectedRows;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
