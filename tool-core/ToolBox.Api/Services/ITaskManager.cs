using ToolBox.Api.Models;

namespace ToolBox.Api.Services;

public interface ITaskManager
{
    Task<IReadOnlyCollection<ToolboxTaskItem>> GetTodayTasksAsync(
        CancellationToken cancellationToken = default
    );

    Task<ToolboxTaskItem> CreateDemoTaskAsync(
        string name,
        int durationSeconds,
        CancellationToken cancellationToken = default
    );

    Task<ToolboxTaskItem> CreateFileRenameTaskAsync(
        CreateFileRenameTaskRequest request,
        CancellationToken cancellationToken = default
    );

    Task<ToolboxTaskItem> CreateYwTaskAsync(
        CreateYwTaskRequest request,
        CancellationToken cancellationToken = default
    );

    Task<bool> CancelTaskAsync(string taskId, CancellationToken cancellationToken = default);
}
