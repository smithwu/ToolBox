namespace ToolBox.Api.Models;

public sealed class FileSystemAccessScopeDto
{
    public string OperatingSystem { get; init; } = string.Empty;

    public List<string> AllowedRoots { get; init; } = [];

    public List<string> BlockedRoots { get; init; } = [];

    public string PolicySummary { get; init; } = string.Empty;
}
