using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Infrastructure.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly GuincheiDbContext _dbContext;

    public AccountRepository(GuincheiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Accounts
            .SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    public async Task<Account?> GetByPhoneAsync(string phone, CancellationToken cancellationToken)
    {
        var normalizedPhone = phone.Trim();

        return await _dbContext.Accounts
            .SingleOrDefaultAsync(entity => entity.Phone == normalizedPhone, cancellationToken);
    }

    public async Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim();

        return await _dbContext.Accounts
            .SingleOrDefaultAsync(entity => entity.Email == normalizedEmail, cancellationToken);
    }

    public async Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        await _dbContext.Accounts.AddAsync(account, cancellationToken);
    }

    public async Task AddRoleAsync(AccountRole role, CancellationToken cancellationToken)
    {
        await _dbContext.AccountRoles.AddAsync(role, cancellationToken);
    }

    public Task UpdateAsync(Account account, CancellationToken cancellationToken)
    {
        _dbContext.Accounts.Update(account);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyCollection<string>> GetRolesAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return await _dbContext.AccountRoles
            .Where(entity => entity.AccountId == accountId)
            .Select(entity => entity.Role)
            .ToArrayAsync(cancellationToken);
    }
}
