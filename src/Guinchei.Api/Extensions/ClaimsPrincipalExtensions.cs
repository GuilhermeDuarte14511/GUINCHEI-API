using System.Security.Claims;
using Guinchei.Application.Common.Exceptions;

namespace Guinchei.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredAccountId(this ClaimsPrincipal principal)
    {
        var accountIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? principal.FindFirstValue(ClaimTypes.Name)
                             ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(accountIdValue, out var accountId))
        {
            throw new ForbiddenException("Authenticated account identifier claim is missing.");
        }

        return accountId;
    }
}
