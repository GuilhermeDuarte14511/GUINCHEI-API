using FluentValidation;
using Guinchei.Application.Common.Exceptions;
using Guinchei.Application.Common.Interfaces;

namespace Guinchei.Application.Accounts.Queries.GetAccountById;

public sealed class GetAccountByIdHandler
{
    private readonly IAccountRepository _accountRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly IRiderRepository _riderRepository;
    private readonly IValidator<GetAccountByIdQuery> _validator;

    public GetAccountByIdHandler(
        IAccountRepository accountRepository,
        IDriverRepository driverRepository,
        IRiderRepository riderRepository,
        IValidator<GetAccountByIdQuery> validator)
    {
        _accountRepository = accountRepository;
        _driverRepository = driverRepository;
        _riderRepository = riderRepository;
        _validator = validator;
    }

    public async Task<AccountDetailsDto> ExecuteAsync(GetAccountByIdQuery query, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var account = await _accountRepository.GetByIdAsync(query.AccountId, cancellationToken);
        if (account is null)
        {
            throw new NotFoundException($"Account '{query.AccountId}' was not found.");
        }

        var roles = await _accountRepository.GetRolesAsync(account.Id, cancellationToken);
        var rider = await _riderRepository.GetByAccountIdAsync(account.Id, cancellationToken);
        var driver = await _driverRepository.GetByAccountIdAsync(account.Id, cancellationToken);

        return new AccountDetailsDto(
            account.Id,
            account.FullName,
            account.Phone,
            account.Email,
            account.Status,
            roles,
            rider is not null,
            rider?.DefaultRegionId,
            driver is not null,
            driver?.ApprovalStatus,
            driver?.IsOnline,
            driver?.ServiceRadiusKm,
            driver?.AvgRating,
            driver?.RatingCount,
            account.CreatedAt,
            account.UpdatedAt);
    }
}
