namespace Guinchei.Domain.Identity;

public sealed class AccountRole
{
    public Guid Id { get; private set; }

    public Guid AccountId { get; private set; }

    public string Role { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    private AccountRole()
    {
    }

    public AccountRole(Guid id, Guid accountId, string role, DateTimeOffset createdAt)
    {
        if (!RoleNames.All.Contains(role))
        {
            throw new ArgumentException($"Role '{role}' is invalid.", nameof(role));
        }

        Id = id;
        AccountId = accountId;
        Role = role;
        CreatedAt = createdAt;
    }
}
