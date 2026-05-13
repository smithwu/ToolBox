namespace ToolBox.Api.Models;

public sealed class FileSystemEntryDto
{
    public string Name { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public long? Size { get; init; }

    public string? Extension { get; init; }

    public DateTime ModifiedAt { get; init; }

    public bool? HasChildren { get; init; }
}

public sealed class FileSystemListResultDto
{
    public string Path { get; init; } = string.Empty;

    public string? ParentPath { get; init; }

    public List<FileSystemEntryDto> Directories { get; init; } = [];

    public List<FileSystemEntryDto> Files { get; init; } = [];
}

public sealed class FileSystemValidationRequest
{
    public string Path { get; set; } = string.Empty;

    public string ExpectedType { get; set; } = "directory";
}

public sealed class FileSystemValidationResultDto
{
    public string Path { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string Type { get; init; } = "unknown";

    public bool Readable { get; init; }

    public bool Writable { get; init; }
}

public sealed class FileSystemDriveDto
{
    public string Name { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;
}

public sealed class FileSystemShortcutDto
{
    public string Label { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Type { get; init; } = "directory";
}
