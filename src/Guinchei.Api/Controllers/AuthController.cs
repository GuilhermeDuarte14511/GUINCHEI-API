using Guinchei.Api.Contracts.Auth;
using Guinchei.Application.Identity.Commands.IssueToken;
using Microsoft.AspNetCore.Mvc;

namespace Guinchei.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IssueTokenHandler _issueTokenHandler;

    public AuthController(IssueTokenHandler issueTokenHandler)
    {
        _issueTokenHandler = issueTokenHandler;
    }

    [HttpPost("token")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TokenResponse>> TokenAsync([FromBody] TokenRequest request, CancellationToken cancellationToken)
    {
        var result = await _issueTokenHandler.ExecuteAsync(
            new IssueTokenCommand(request.Phone, request.Role),
            cancellationToken);

        if (!result.Succeeded)
        {
            return result.FailureReason switch
            {
                IssueTokenFailureReason.Unauthorized => Unauthorized(),
                IssueTokenFailureReason.Forbidden => Forbid(),
                _ => Unauthorized()
            };
        }

        return Ok(new TokenResponse(
            result.AccessToken!,
            result.ExpiresAtUtc!.Value,
            result.AccountId!.Value,
            result.Roles));
    }
}
