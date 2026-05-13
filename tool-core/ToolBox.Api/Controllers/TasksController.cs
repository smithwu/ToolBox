using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolBox.Api.Models;
using ToolBox.Api.Services;

namespace ToolBox.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskManager _taskManager;

    public TasksController(ITaskManager taskManager)
    {
        _taskManager = taskManager;
    }

    [HttpGet]
    public async Task<
        ActionResult<ApiResponse<IReadOnlyCollection<ToolboxTaskItem>>>
    > GetTodayTasks(CancellationToken cancellationToken)
    {
        var tasks = await _taskManager.GetTodayTasksAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<ToolboxTaskItem>>.Ok(tasks));
    }

    [HttpPost("demo")]
    public async Task<ActionResult<ApiResponse<ToolboxTaskItem>>> CreateDemoTask(
        [FromBody] CreateDemoTaskRequest? request,
        CancellationToken cancellationToken
    )
    {
        var payload = request ?? new CreateDemoTaskRequest();
        var task = await _taskManager.CreateDemoTaskAsync(
            payload.Name,
            payload.DurationSeconds,
            cancellationToken
        );
        return Ok(ApiResponse<ToolboxTaskItem>.Ok(task, "任务已创建"));
    }

    [HttpPost("file-rename")]
    public async Task<ActionResult<ApiResponse<ToolboxTaskItem>>> CreateFileRenameTask(
        [FromBody] CreateFileRenameTaskRequest request,
        CancellationToken cancellationToken
    )
    {
        var task = await _taskManager.CreateFileRenameTaskAsync(request, cancellationToken);
        return Ok(ApiResponse<ToolboxTaskItem>.Ok(task, "批量重命名任务已创建"));
    }

    [HttpPost("create-yw-task")]
    public async Task<ActionResult<ApiResponse<ToolboxTaskItem>>> CreateYwTask(
        [FromBody] CreateYwTaskRequest request,
        CancellationToken cancellationToken
    )
    {
        var payload = request ?? new CreateYwTaskRequest();
        var task = await _taskManager.CreateYwTaskAsync(payload, cancellationToken);
        return Ok(ApiResponse<ToolboxTaskItem>.Ok(task, "业务任务已创建"));
    }

    [HttpDelete("{taskId}")]
    public async Task<ActionResult<ApiResponse<object>>> CancelTask(
        string taskId,
        CancellationToken cancellationToken
    )
    {
        var cancelled = await _taskManager.CancelTaskAsync(taskId, cancellationToken);

        if (!cancelled)
        {
            return NotFound(ApiResponse<object>.Fail("任务不存在或已结束"));
        }

        return Ok(ApiResponse<object>.Ok(new { taskId }, "任务取消请求已发送"));
    }

    [HttpGet("{taskId}/download")]
    public async Task<IActionResult> DownloadYwTaskResult(
        string taskId,
        CancellationToken cancellationToken
    )
    {
        var tasks = await _taskManager.GetTodayTasksAsync(cancellationToken);
        var task = tasks.FirstOrDefault(t => t.Id == taskId);

        if (task == null)
        {
            return NotFound(ApiResponse<object>.Fail("任务不存在"));
        }

        if (task.Status != ToolboxTaskStatus.Completed)
        {
            return BadRequest(ApiResponse<object>.Fail("任务尚未完成"));
        }

        if (string.IsNullOrEmpty(task.Result))
        {
            return NotFound(ApiResponse<object>.Fail("任务结果文件不存在"));
        }

        // 直接使用 task.Result 中保存的压缩包路径
        var zipPath = task.Result;

        if (!System.IO.File.Exists(zipPath))
        {
            return NotFound(ApiResponse<object>.Fail("压缩包文件不存在"));
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(zipPath, cancellationToken);
        var fileName = $"yw_task_{taskId}_{DateTime.Now:yyyyMMddHHmmss}.zip";

        return File(fileBytes, "application/zip", fileName);
    }
}
