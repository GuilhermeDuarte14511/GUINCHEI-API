using Guinchei.Domain.Identity;

namespace Guinchei.Application.Accounts.Services;

public interface IAccountProvisioningService
{
    Task<Account> CreateAccountWithRoleAsync(
        string fullName,
        string phone,
        string? email,
        string role,
        CancellationToken cancellationToken);
}
