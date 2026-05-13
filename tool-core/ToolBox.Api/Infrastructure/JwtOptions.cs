namespace ToolBox.Api.Infrastructure;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ToolBox.Api";

    public string Audience { get; set; } = "ToolBox.Client";

    public string SecretKey { get; set; } = "ChangeThisSecretKeyForLocalDevelopment123!";

    public int ExpiresInHours { get; set; } = 24;
}
