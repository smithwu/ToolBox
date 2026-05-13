namespace ToolBox.Api.Infrastructure;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public string Password { get; set; } = "admin123";
}
