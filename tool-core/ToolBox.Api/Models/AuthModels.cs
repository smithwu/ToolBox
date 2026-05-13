namespace ToolBox.Api.Models;

public sealed class LoginRequest
{
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponse
{
    public string Token { get; init; } = string.Empty;

    public int ExpiresIn { get; init; }
}
