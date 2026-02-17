using Guinchei.Domain.Identity;

namespace Guinchei.Application.Common.Interfaces;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Account?> GetByPhoneAsync(string phone, CancellationToken cancellationToken);

    Task<Account?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    Task AddAsync(Account account, CancellationToken cancellationToken);

    Task AddRoleAsync(AccountRole role, CancellationToken cancellationToken);

    Task UpdateAsync(Account account, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetRolesAsync(Guid accountId, CancellationToken cancellationToken);
}

