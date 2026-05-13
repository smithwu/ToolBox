namespace ToolBox.Api.Models;

public sealed class UpdatePasswordRequest
{
    public string OldPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
