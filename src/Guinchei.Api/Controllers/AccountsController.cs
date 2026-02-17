using Guinchei.Api.Authorization;
using Guinchei.Api.Contracts.Accounts;
using Guinchei.Api.Extensions;
using Guinchei.Application.Accounts.Commands.RegisterAdminAccount;
using Guinchei.Application.Accounts.Commands.RegisterDriverAccount;
using Guinchei.Application.Accounts.Commands.RegisterRiderAccount;
using Guinchei.Application.Accounts.Commands.UpdateDriverApproval;
using Guinchei.Application.Accounts.Queries.GetAccountById;
using Guinchei.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Guinchei.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController : ControllerBase
{
    private readonly GetAccountByIdHandler _getAccountByIdHandler;
    private readonly RegisterAdminAccountHandler _registerAdminAccountHandler;
    private readonly RegisterDriverAccountHandler _registerDriverAccountHandler;
    private readonly RegisterRiderAccountHandler _registerRiderAccountHandler;
    private readonly UpdateDriverApprovalHandler _updateDriverApprovalHandler;

    public AccountsController(
        GetAccountByIdHandler getAccountByIdHandler,
        RegisterAdminAccountHandler registerAdminAccountHandler,
        RegisterDriverAccountHandler registerDriverAccountHandler,
        RegisterRiderAccountHandler registerRiderAccountHandler,
        UpdateDriverApprovalHandler updateDriverApprovalHandler)
    {
        _getAccountByIdHandler = getAccountByIdHandler;
        _registerAdminAccountHandler = registerAdminAccountHandler;
        _registerDriverAccountHandler = registerDriverAccountHandler;
        _registerRiderAccountHandler = registerRiderAccountHandler;
        _updateDriverApprovalHandler = updateDriverApprovalHandler;
    }

    [HttpPost("riders")]
    [AllowAnonymous]
    [ProducesResponseType<AccountCreatedResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountCreatedResponse>> CreateRiderAsync(
        [FromBody] CreateRiderAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registerRiderAccountHandler.ExecuteAsync(
            new RegisterRiderAccountCommand(
                request.FullName,
                request.Phone,
                request.Email,
                request.DefaultRegionId),
            cancellationToken);

        var response = new AccountCreatedResponse(
            result.AccountId,
            result.FullName,
            result.Phone,
            result.Email,
            [RoleNames.Rider],
            null,
            result.CreatedAt);

        return CreatedAtAction(nameof(GetByIdAsync), new { accountId = result.AccountId }, response);
    }

    [HttpPost("drivers")]
    [AllowAnonymous]
    [ProducesResponseType<AccountCreatedResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountCreatedResponse>> CreateDriverAsync(
        [FromBody] CreateDriverAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registerDriverAccountHandler.ExecuteAsync(
            new RegisterDriverAccountCommand(
                request.FullName,
                request.Phone,
                request.Email,
                request.ServiceRadiusKm,
                request.Vehicle?.TowServiceTypeId,
                request.Vehicle?.Plate,
                request.Vehicle?.Model,
                request.Vehicle?.IsPrimary ?? true,
                request.InitialLatitude,
                request.InitialLongitude),
            cancellationToken);

        var response = new AccountCreatedResponse(
            result.AccountId,
            result.FullName,
            result.Phone,
            result.Email,
            [RoleNames.Driver],
            result.DriverApprovalStatus.ToString(),
            result.CreatedAt);

        return CreatedAtAction(nameof(GetByIdAsync), new { accountId = result.AccountId }, response);
    }

    [HttpPost("admins")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    [ProducesResponseType<AccountCreatedResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountCreatedResponse>> CreateAdminAsync(
        [FromBody] CreateAdminAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registerAdminAccountHandler.ExecuteAsync(
            new RegisterAdminAccountCommand(request.FullName, request.Phone, request.Email),
            cancellationToken);

        var response = new AccountCreatedResponse(
            result.AccountId,
            result.FullName,
            result.Phone,
            result.Email,
            [RoleNames.Admin],
            null,
            result.CreatedAt);

        return CreatedAtAction(nameof(GetByIdAsync), new { accountId = result.AccountId }, response);
    }

    [HttpPost("{accountId:guid}/driver-approval")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    [ProducesResponseType<DriverApprovalResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DriverApprovalResponse>> UpdateDriverApprovalAsync(
        [FromRoute] Guid accountId,
        [FromBody] UpdateDriverApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var adminAccountId = User.GetRequiredAccountId();

        var result = await _updateDriverApprovalHandler.ExecuteAsync(
            new UpdateDriverApprovalCommand(accountId, request.ApprovalStatus, adminAccountId),
            cancellationToken);

        return Ok(new DriverApprovalResponse(result.AccountId, result.ApprovalStatus.ToString()));
    }

    [HttpGet("{accountId:guid}")]
    [Authorize(Policy = PolicyNames.AdminOnly)]
    [ProducesResponseType<AccountDetailsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDetailsResponse>> GetByIdAsync(
        [FromRoute] Guid accountId,
        CancellationToken cancellationToken)
    {
        var result = await _getAccountByIdHandler.ExecuteAsync(new GetAccountByIdQuery(accountId), cancellationToken);

        return Ok(new AccountDetailsResponse(
            result.AccountId,
            result.FullName,
            result.Phone,
            result.Email,
            result.AccountStatus.ToString(),
            result.Roles,
            result.HasRiderProfile,
            result.RiderDefaultRegionId,
            result.HasDriverProfile,
            result.DriverApprovalStatus?.ToString(),
            result.DriverIsOnline,
            result.DriverServiceRadiusKm,
            result.DriverAvgRating,
            result.DriverRatingCount,
            result.CreatedAt,
            result.UpdatedAt));
    }
}
