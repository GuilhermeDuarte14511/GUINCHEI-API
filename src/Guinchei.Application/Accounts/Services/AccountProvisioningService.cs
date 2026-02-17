using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;

namespace Guinchei.Application.Accounts.Services;

public sealed class AccountProvisioningService : IAccountProvisioningService
{
    private readonly IAccountRepository _accountRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AccountProvisioningService(IAccountRepository accountRepository, IDateTimeProvider dateTimeProvider)
    {
        _accountRepository = accountRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Account> CreateAccountWithRoleAsync(
        string fullName,
        string phone,
        string? email,
        string role,
        CancellationToken cancellationToken)
    {
        if (!RoleNames.All.Contains(role))
        {
            throw new ConflictException($"Role '{role}' is invalid.");
        }

        var existingAccount = await _accountRepository.GetByPhoneAsync(phone, cancellationToken);
        if (existingAccount is not null)
        {
            throw new ConflictException($"An account already exists for phone '{phone}'.");
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var existingEmailAccount = await _accountRepository.GetByEmailAsync(email, cancellationToken);
            if (existingEmailAccount is not null)
            {
                throw new ConflictException($"An account already exists for email '{email}'.");
            }
        }

        var now = _dateTimeProvider.UtcNow;
        var account = new Account(Guid.NewGuid(), fullName, phone, email, now);

        await _accountRepository.AddAsync(account, cancellationToken);
        await _accountRepository.AddRoleAsync(new AccountRole(Guid.NewGuid(), account.Id, role, now), cancellationToken);

        return account;
    }
}
