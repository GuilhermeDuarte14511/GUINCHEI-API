using Guinchei.Domain.Common;

namespace Guinchei.Domain.Identity;

public sealed class Account : AggregateRoot
{
    public Guid Id { get; private set; }

    public string FullName { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public AccountStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Account()
    {
    }

    public Account(Guid id, string fullName, string phone, string? email, DateTimeOffset now)
    {
        Id = id;
        FullName = NormalizeRequired(fullName, nameof(fullName), 120);
        Phone = NormalizeRequired(phone, nameof(phone), 32);
        Email = NormalizeOptional(email, nameof(email), 120);
        Status = AccountStatus.Active;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void UpdateProfile(string fullName, string phone, string? email, DateTimeOffset now)
    {
        FullName = NormalizeRequired(fullName, nameof(fullName), 120);
        Phone = NormalizeRequired(phone, nameof(phone), 32);
        Email = NormalizeOptional(email, nameof(email), 120);
        UpdatedAt = now;
    }

    public void Block(DateTimeOffset now)
    {
        Status = AccountStatus.Blocked;
        UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now)
    {
        Status = AccountStatus.Active;
        UpdatedAt = now;
    }

    private static string NormalizeRequired(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(paramName, $"Value exceeds {maxLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(paramName, $"Value exceeds {maxLength} characters.");
        }

        return normalized;
    }
}
