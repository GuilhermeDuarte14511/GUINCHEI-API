using System.Security.Claims;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Domain.Drivers;
using Guinchei.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Guinchei.Api.Authorization;

public sealed class ApprovedDriverRequirement : IAuthorizationRequirement;

public sealed class ApprovedDriverRequirementHandler : AuthorizationHandler<ApprovedDriverRequirement>
{
    private readonly IDriverRepository _driverRepository;

    public ApprovedDriverRequirementHandler(IDriverRepository driverRepository)
    {
        _driverRepository = driverRepository;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ApprovedDriverRequirement requirement)
    {
        if (!context.User.IsInRole(RoleNames.Driver))
        {
            return;
        }

        var accountIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? context.User.FindFirstValue("sub");

        if (!Guid.TryParse(accountIdValue, out var accountId))
        {
            return;
        }

        var driver = await _driverRepository.GetByAccountIdAsync(accountId, CancellationToken.None);
        if (driver is not null && driver.ApprovalStatus == DriverApprovalStatus.Approved)
        {
            context.Succeed(requirement);
        }
    }
}
