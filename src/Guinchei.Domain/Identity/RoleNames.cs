namespace Guinchei.Domain.Identity;

public static class RoleNames
{
    public const string Rider = "Rider";
    public const string Driver = "Driver";
    public const string Admin = "Admin";

    public static readonly IReadOnlyCollection<string> All = [Rider, Driver, Admin];
}
