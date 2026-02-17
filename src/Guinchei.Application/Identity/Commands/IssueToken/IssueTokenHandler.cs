using FluentValidation;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Domain.Identity;

namespace Guinchei.Application.Identity.Commands.IssueToken;

public sealed class IssueTokenHandler
{
    private static readonly IReadOnlyCollection<string> EmptyRoles = [];
    private readonly IAccountRepository _accountRepository;
    private readonly ITokenIssuer _tokenIssuer;
    private readonly IValidator<IssueTokenCommand> _validator;

    public IssueTokenHandler(
        IAccountRepository accountRepository,
        ITokenIssuer tokenIssuer,
        IValidator<IssueTokenCommand> validator)
    {
        _accountRepository = accountRepository;
        _tokenIssuer = tokenIssuer;
        _validator = validator;
    }

    public async Task<IssueTokenResult> ExecuteAsync(IssueTokenCommand command, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(command, cancellationToken);

        var account = await _accountRepository.GetByPhoneAsync(command.Phone, cancellationToken);
        if (account is null)
        {
            return new IssueTokenResult(
                false,
                IssueTokenFailureReason.Unauthorized,
                null,
                null,
                null,
                EmptyRoles);
        }

        if (account.Status != AccountStatus.Active)
        {
            return new IssueTokenResult(
                false,
                IssueTokenFailureReason.Forbidden,
                null,
                null,
                null,
                EmptyRoles);
        }

        var accountRoles = await _accountRepository.GetRolesAsync(account.Id, cancellationToken);
        if (accountRoles.Count == 0)
        {
            return new IssueTokenResult(
                false,
                IssueTokenFailureReason.Forbidden,
                null,
                null,
                null,
                EmptyRoles);
        }

        IReadOnlyCollection<string> selectedRoles = accountRoles;
        if (!string.IsNullOrWhiteSpace(command.RequestedRole))
        {
            var requestedRole = command.RequestedRole.Trim();
            if (!accountRoles.Any(role => string.Equals(role, requestedRole, StringComparison.OrdinalIgnoreCase)))
            {
                return new IssueTokenResult(
                    false,
                    IssueTokenFailureReason.Forbidden,
                    null,
                    null,
                    null,
                    EmptyRoles);
            }

            selectedRoles = [requestedRole];
        }

        var issuedToken = _tokenIssuer.Generate(new AuthenticatedUser(account.Id, account.Phone, selectedRoles));

        return new IssueTokenResult(
            true,
            IssueTokenFailureReason.None,
            issuedToken.Token,
            issuedToken.ExpiresAtUtc,
            account.Id,
            selectedRoles);
    }
}
