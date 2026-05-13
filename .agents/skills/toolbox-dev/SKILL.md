---
name: toolbox-dev
description: Guide for developing and maintaining tools in the ToolBox project (F:\工具箱). Use when adding new tools, fixing tool bugs, modifying task logic, or asking about the toolbox architecture. Covers both backend (ASP.NET Core + SignalR + SQLite) and frontend (Vue 3 + antdv-next + TypeScript).
---

# ToolBox Development Skill

This skill provides the architecture, conventions, and step-by-step workflow for developing tools in the ToolBox project.

## Project Overview

A local-deployed toolbox application with:
- **Frontend**: Vue 3 + TypeScript + Vite + antdv-next (Ant Design Vue)
- **Backend**: C# / ASP.NET Core (.NET 10) + SignalR + SQLite + Dapper
- **Real-time**: SignalR for task progress push
- **Auth**: JWT (password configured on server)
- **Task history**: Only keeps today's records

## Directory Structure

```
F:\工具箱\
├── tool-core\ToolBox.Api\          # Backend
│   ├── Controllers\                # API controllers
│   ├── Data\                       # DbContext + Entities
│   │   └── Entities\TaskRecordEntity.cs
│   ├── Hubs\TaskHub.cs             # SignalR hub
│   ├── Infrastructure\             # Auth options, JWT config
│   ├── Models\                     # Request/Response models, enums
│   │   └── TaskModels.cs           # ToolboxTaskItem, ToolboxTaskStatus, request DTOs
│   ├── Services\                   # Business logic
│   │   ├── ITaskManager.cs         # Task manager interface
│   │   └── DbTaskManager.cs        # Task manager implementation (core logic)
│   └── Program.cs                  # App startup, DI, middleware
├── tool-ui\                        # Frontend
│   └── src\
│       ├── api\                    # HTTP client + API functions
│       │   ├── http.ts             # Axios instance with JWT interceptor
│       │   └── tasks.ts            # Task API calls
│       ├── components\
│       │   ├── TaskListPanel.vue   # Shared task list component (shows tasks, download, cancel)
│       │   ├── MainLayout.vue      # App layout with sidebar
│       │   └── PathPicker.vue      # Directory picker component
│       ├── composables\
│       │   └── useTaskCenter.ts    # Shared task state, SignalR bindings, task operations
│       ├── data\
│       │   └── tools.ts            # Tool registry (title, description, route, category)
│       ├── router\index.ts         # Vue Router config
│       ├── services\signalr.ts     # SignalR connection management
│       ├── types\task.ts           # TypeScript types for tasks
│       └── views\                  # Page components
│           ├── YwTaskTool.vue      # Business task tool
│           ├── FileRenameTool.vue  # File rename tool
│           ├── TaskDemoTool.vue    # Demo task tool
│           ├── TaskMonitor.vue     # Task monitor (all tasks)
│           ├── ToolsLanding.vue    # Tool center landing page
│           ├── Tools.vue           # Tools wrapper (router-view)
│           ├── Overview.vue        # Dashboard overview
│           ├── Settings.vue        # Settings page
│           └── Home.vue            # Login page
├── publish\                        # Published output
├── start-toolbox.cmd               # Start script
├── publish-toolbox.cmd             # Publish script
└── 工具箱.sln                      # Solution file
```

## Key Conventions

### Enum Serialization
Backend enums are serialized as **strings** (configured via `JsonStringEnumConverter` in Program.cs). Frontend comparisons use string values like `'Completed'`, `'Running'`, `'Pending'`, `'Failed'`, `'Cancelled'`.

### Task Types
Each tool has a unique task type string:
- `"Demo"` - Demo task
- `"FileRename"` - File rename task
- `"YwTask"` - Business task

### Task Lifecycle
```
Pending → Running → Completed / Failed / Cancelled
```

### SignalR Events
- Server → Client: `TaskCreated`, `TaskUpdated`, `TaskCompleted`, `TaskFailed`, `TaskCancelled`
- Client → Server: `SubscribeTask(taskId)`, `UnsubscribeTask(taskId)`, `SubscribeDashboard()`

### Component Communication
- `TaskListPanel.vue` is a shared component used by all tool pages
- Download logic is implemented **inside** `TaskListPanel.vue` directly (not via emit or prop)
- Cancel and refresh use `emit` events
- Task state is managed in `useTaskCenter.ts` composable (singleton pattern with module-level state)

## Adding a New Tool - Step by Step

### Step 1: Define the Tool Metadata

Add entry to `tool-ui/src/data/tools.ts`:

```typescript
{
  key: 'my-new-tool',
  title: '新工具名称',
  description: '工具描述',
  route: '/tools/my-new-tool',
  category: '工具分类',  // e.g. '业务工具', '文件工具', '任务工具'
  badge: '已接入',
  summary: '简短摘要',
  tags: ['标签1', '标签2'],
  icon: 'Xx',  // 2-char icon
}
```

### Step 2: Create the Frontend View

Create `tool-ui/src/views/MyNewTool.vue`:

```vue
<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'

const {
  state,
  loadTasks,
  handleCancelTask,
  statusColor,
  initTaskCenter,
  cleanupTaskCenter,
} = useTaskCenter()

onMounted(async () => {
  await initTaskCenter()
})

onUnmounted(async () => {
  await cleanupTaskCenter()
})

// Add your form state and submit handler here
</script>

<template>
  <div class="tool-detail-stack">
    <a-card :bordered="false" class="panel-card">
      <template #title>新工具名称</template>
      <p class="tool-detail__description">工具描述</p>

      <a-form layout="vertical">
        <!-- Your form fields here -->
        <a-button type="primary" :loading="state.creating" @click="handleCreateMyTask">
          执行
        </a-button>
      </a-form>
    </a-card>

    <TaskListPanel
      title="相关任务"
      empty-description="还没有任务"
      :loading="state.loading"
      :tasks="state.tasks"
      :status-color="statusColor"
      @cancel="handleCancelTask"
      @refresh="loadTasks"
    />
  </div>
</template>
```

### Step 3: Add Route

In `tool-ui/src/router/index.ts`, add under the `tools` children:

```typescript
{
  path: 'my-new-tool',
  name: 'MyNewTool',
  component: () => import('../views/MyNewTool.vue'),
  meta: { title: '新工具名称' },
},
```

### Step 4: Create Request Model (Backend)

In `tool-core/ToolBox.Api/Models/TaskModels.cs`:

```csharp
public sealed class CreateMyNewTaskRequest
{
    public string Field1 { get; set; } = string.Empty;
    public int Field2 { get; set; }
}
```

### Step 5: Add Interface Method

In `tool-core/ToolBox.Api/Services/ITaskManager.cs`:

```csharp
Task<ToolboxTaskItem> CreateMyNewTaskAsync(
    CreateMyNewTaskRequest request,
    CancellationToken cancellationToken = default
);
```

### Step 6: Implement Task Logic (Backend)

In `tool-core/ToolBox.Api/Services/DbTaskManager.cs`:

```csharp
public async Task<ToolboxTaskItem> CreateMyNewTaskAsync(
    CreateMyNewTaskRequest request,
    CancellationToken cancellationToken = default
)
{
    await CleanupOldTasksAsync(cancellationToken);

    var entity = new TaskRecordEntity
    {
        Name = $"新工具 - {request.Field1}",
        Type = "MyNewTask",  // Unique task type string
        Status = ToolboxTaskStatus.Pending,
        Progress = 0,
        CurrentStep = "等待执行",
        CreatedAt = DateTime.Now,
    };

    await using (var scope = _scopeFactory.CreateAsyncScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.TaskRecords.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    var cts = new CancellationTokenSource();
    _cancellations[entity.Id] = cts;

    _ = RunMyNewTaskAsync(entity.Id, request, cts.Token);

    return MapToModel(entity);
}

private async Task RunMyNewTaskAsync(
    string taskId,
    CreateMyNewTaskRequest request,
    CancellationToken cancellationToken
)
{
    try
    {
        var task = await UpdateTaskAsync(taskId, entity =>
        {
            entity.Status = ToolboxTaskStatus.Running;
            entity.StartedAt = DateTime.Now;
            entity.CurrentStep = "初始化";
        }, cancellationToken);

        await BroadcastTaskCreatedAsync(task);

        // === Your business logic here ===
        // Use UpdateTaskAsync + BroadcastTaskUpdatedAsync to report progress

        task = await UpdateTaskAsync(taskId, entity =>
        {
            entity.Status = ToolboxTaskStatus.Completed;
            entity.Progress = 100;
            entity.CurrentStep = "处理完成";
            entity.Result = "结果信息";
            entity.CompletedAt = DateTime.Now;
        }, CancellationToken.None);

        await BroadcastTaskCompletedAsync(task);
    }
    catch (OperationCanceledException)
    {
        var task = await UpdateTaskAsync(taskId, entity =>
        {
            entity.Status = ToolboxTaskStatus.Cancelled;
            entity.CurrentStep = "任务已取消";
            entity.CompletedAt = DateTime.Now;
        }, CancellationToken.None);

        await BroadcastTaskCancelledAsync(task);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Task {TaskId} failed", taskId);

        var task = await UpdateTaskAsync(taskId, entity =>
        {
            entity.Status = ToolboxTaskStatus.Failed;
            entity.CurrentStep = "任务失败";
            entity.ErrorMessage = ex.Message;
            entity.CompletedAt = DateTime.Now;
        }, CancellationToken.None);

        await BroadcastTaskFailedAsync(task, ex.Message);
    }
    finally
    {
        if (_cancellations.TryRemove(taskId, out var cts))
        {
            cts.Dispose();
        }
    }
}
```

### Step 7: Add API Endpoint

In `tool-core/ToolBox.Api/Controllers/TasksController.cs`:

```csharp
[HttpPost("my-new-task")]
public async Task<ActionResult<ApiResponse<ToolboxTaskItem>>> CreateMyNewTask(
    [FromBody] CreateMyNewTaskRequest request,
    CancellationToken cancellationToken
)
{
    var task = await _taskManager.CreateMyNewTaskAsync(request, cancellationToken);
    return Ok(ApiResponse<ToolboxTaskItem>.Ok(task, "任务已创建"));
}
```

### Step 8: Add Frontend API Call

In `tool-ui/src/api/tasks.ts`:

```typescript
export function createMyNewTask(payload: CreateMyNewTaskRequest) {
  return http.post<ApiResponse<ToolboxTaskItem>>('/tasks/my-new-task', payload)
}
```

### Step 9: Add TypeScript Types

In `tool-ui/src/types/task.ts`:

```typescript
export interface CreateMyNewTaskRequest {
  field1: string
  field2: number
}
```

### Step 10: Add to useTaskCenter (if needed)

In `tool-ui/src/composables/useTaskCenter.ts`:
- Add form reactive state
- Add create handler function
- Export from `useTaskCenter()`

## Adding Download Support for a New Task Type

If your task produces a downloadable file:

1. In `DbTaskManager.cs`, save the file path to `entity.Result`:
   ```csharp
   entity.Result = filePath; // Full path to the generated file
   ```

2. In `TaskListPanel.vue`, the download button shows when `task.status === 'Completed' && task.type === 'YwTask'`. To support your new type, update the condition:
   ```vue
   v-if="task.status === 'Completed' && (task.type === 'YwTask' || task.type === 'MyNewTask')"
   ```

3. The download endpoint `GET /api/tasks/{taskId}/download` reads the file path from `task.Result` and returns the file.

## Build & Run Commands

```bash
# Build backend (includes frontend build via MSBuild target)
dotnet build tool-core/ToolBox.Api/ToolBox.Api.csproj

# Build frontend only
cd tool-ui && pnpm run build

# Start the application
.\start-toolbox.cmd

# Publish for deployment
.\publish-toolbox.cmd
```

## Common Pitfalls

1. **Enum values**: Always compare status as strings (`'Completed'` not `2`). The `JsonStringEnumConverter` is configured in `Program.cs`.

2. **Props named with `on` prefix**: Vue 3 treats props starting with `on` as event listeners. Never name a prop `onXxx` — use a different name like `xxxHandler`.

3. **Task type matching**: The `Type` field in `TaskRecordEntity` must exactly match the string used in frontend `v-if` conditions.

4. **SignalR subscription**: After creating a task, always subscribe to it:
   ```typescript
   await getSignalRConnection()?.invoke('SubscribeTask', response.data.data.id)
   ```

5. **File downloads**: Use `responseType: 'blob'` in axios. Create download via `URL.createObjectURL` + temporary `<a>` element.

6. **Timeout**: Default axios timeout is 15 seconds. For long-running API calls (like file downloads), increase it:
   ```typescript
   http.get(url, { responseType: 'blob', timeout: 300000 })
   ```

7. **Frontend build output**: Vite outputs to `../tool-core/ToolBox.Api/wwwroot/` so the backend serves the SPA directly.

8. **Task cleanup**: Old tasks (before today) are automatically cleaned up by `CleanupOldTasksAsync`.
