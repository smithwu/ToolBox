namespace ToolBox.Api.Models;

public enum ToolboxTaskStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled,
}

public sealed class ToolboxTaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public ToolboxTaskStatus Status { get; set; } = ToolboxTaskStatus.Pending;

    public int Progress { get; set; }

    public string CurrentStep { get; set; } = string.Empty;

    public string? Result { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }
}

public sealed class CreateDemoTaskRequest
{
    public string Name { get; set; } = "示例长任务";

    public int DurationSeconds { get; set; } = 12;
}

public sealed class CreateFileRenameTaskRequest
{
    public string DirectoryPath { get; set; } = string.Empty;

    public string SearchPattern { get; set; } = "*";

    public string Prefix { get; set; } = "renamed";

    public int StartIndex { get; set; } = 1;
}

public sealed class CreateYwTaskRequest
{
    public string FromYwlx { get; set; } = string.Empty;

    public string ToYwlx { get; set; } = string.Empty;

    public string FromConnection { get; set; } = string.Empty;

    public string ToConnection { get; set; } = string.Empty;

    public string YwName { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public string WebApi { get; set; } = string.Empty;
}

public sealed class TaskProgressMessage
{
    public string TaskId { get; init; } = string.Empty;

    public string TaskName { get; init; } = string.Empty;

    public ToolboxTaskStatus Status { get; init; }

    public int Percentage { get; init; }

    public string CurrentStep { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; } = DateTime.Now;
}
