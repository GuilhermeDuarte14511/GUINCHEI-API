using System.Security.Claims;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Guinchei.Api.Authorization;

public sealed class RiderProfileRequirement : IAuthorizationRequirement;

public sealed class RiderProfileRequirementHandler : AuthorizationHandler<RiderProfileRequirement>
{
    private readonly IAccountRepository _accountRepository;
    private readonly IRiderRepository _riderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RiderProfileRequirementHandler(
        IAccountRepository accountRepository,
        IRiderRepository riderRepository,
        IUnitOfWork unitOfWork)
    {
        _accountRepository = accountRepository;
        _riderRepository = riderRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RiderProfileRequirement requirement)
    {
        if (!context.User.IsInRole(RoleNames.Rider))
        {
            return;
        }

        var accountIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? context.User.FindFirstValue("sub");

        if (!Guid.TryParse(accountIdValue, out var accountId))
        {
            return;
        }

        var rider = await _riderRepository.GetByAccountIdAsync(accountId, CancellationToken.None);
        if (rider is not null)
        {
            context.Succeed(requirement);
            return;
        }

        var account = await _accountRepository.GetByIdAsync(accountId, CancellationToken.None);
        if (account is null || account.Status != AccountStatus.Active)
        {
            return;
        }

        await _riderRepository.EnsureCreatedAsync(accountId, CancellationToken.None);
        await _unitOfWork.SaveChangesAsync(CancellationToken.None);
        context.Succeed(requirement);
    }
}
