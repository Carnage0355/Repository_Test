namespace TaskFlow.Api.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "TaskFlow.Api";
    public string Audience { get; init; } = "TaskFlow.Clients";
    public string SigningKey { get; init; } = string.Empty;
    public string DemoAccessCode { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 60;
}