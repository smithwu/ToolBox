using ToolBox.Api.Models;

namespace ToolBox.Api.Data.Entities;

public sealed class TaskRecordEntity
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
