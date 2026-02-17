namespace Guinchei.Application.Common.Models;

public sealed record AuthenticatedUser(Guid AccountId, string Phone, IReadOnlyCollection<string> Roles);

