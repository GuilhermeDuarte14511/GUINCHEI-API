namespace Guinchei.Api.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "Guinchei";

    public string Audience { get; init; } = "GuincheiClients";

    public string SecretKey { get; init; } = "CHANGE_ME_32_CHARS_MINIMUM_SECRET";

    public int ExpirationMinutes { get; init; } = 120;
}
