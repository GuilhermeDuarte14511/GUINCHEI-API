namespace Guinchei.Application.Identity.Commands.IssueToken;

public sealed record IssueTokenCommand(string Phone, string? RequestedRole);
