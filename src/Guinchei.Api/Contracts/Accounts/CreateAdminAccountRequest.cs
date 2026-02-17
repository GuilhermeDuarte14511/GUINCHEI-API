namespace Guinchei.Api.Contracts.Accounts;

public sealed record CreateAdminAccountRequest(
    string FullName,
    string Phone,
    string? Email);
