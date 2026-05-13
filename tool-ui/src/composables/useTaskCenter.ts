import { computed, reactive } from 'vue'
import { message } from 'antdv-next'
import { cancelTask, createDemoTask, createFileRenameTask, createYwTask, downloadYwTaskResult } from '@/api/tasks'
import {
  ensureSignalRConnection,
  getSignalRConnection,
  stopSignalRConnection,
} from '@/services/signalr'
import type { TaskProgressMessage, ToolboxTaskItem } from '@/types/task'

const createForm = reactive({
  name: '示例长任务',
  durationSeconds: 12,
})

const renameForm = reactive({
  directoryPath: '',
  searchPattern: '*',
  prefix: 'renamed',
  startIndex: 1,
})

const ywForm = reactive({
  fromYwlx: '',
  toYwlx: '',
  fromConnection: '',
  toConnection: '',
  ywName: '',
  userId: '',
  webApi: '',
})

const state = reactive({
  loading: false,
  creating: false,
  tasks: [] as ToolboxTaskItem[],
})

const taskMap = computed<Map<string, ToolboxTaskItem>>(
  () => new Map(state.tasks.map((task: ToolboxTaskItem) => [task.id, task])),
)

function sortTasks() {
  state.tasks.sort(
    (a: ToolboxTaskItem, b: ToolboxTaskItem) =>
      new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime(),
  )
}

function upsertTask(task: ToolboxTaskItem) {
  const existing = taskMap.value.get(task.id)

  if (existing) {
    Object.assign(existing, task)
  } else {
    state.tasks.unshift(task)
  }

  sortTasks()
}

function applyProgress(progress: TaskProgressMessage) {
  const task = taskMap.value.get(progress.taskId)

  if (!task) {
    return
  }

  task.status = progress.status
  task.progress = progress.percentage
  task.currentStep = progress.currentStep
}

async function loadTasks() {
  state.loading = true

  try {
    const { getTasks } = await import('@/api/tasks')
    const response = await getTasks()
    state.tasks = response.data.data
    sortTasks()
  } catch (error) {
    console.error(error)
    message.error('加载任务失败')
  } finally {
    state.loading = false
  }
}

async function handleCreateTask() {
  state.creating = true

  try {
    const response = await createDemoTask({
      name: createForm.name,
      durationSeconds: createForm.durationSeconds,
    })

    upsertTask(response.data.data)
    await getSignalRConnection()?.invoke('SubscribeTask', response.data.data.id)
    message.success('任务已创建')
  } catch (error) {
    console.error(error)
    message.error('创建任务失败')
  } finally {
    state.creating = false
  }
}

async function handleCreateRenameTask() {
  if (!renameForm.directoryPath.trim()) {
    message.warning('请输入要处理的目录路径')
    return
  }

  state.creating = true

  try {
    const response = await createFileRenameTask({
      directoryPath: renameForm.directoryPath.trim(),
      searchPattern: renameForm.searchPattern.trim() || '*',
      prefix: renameForm.prefix.trim() || 'renamed',
      startIndex: renameForm.startIndex,
    })

    upsertTask(response.data.data)
    await getSignalRConnection()?.invoke('SubscribeTask', response.data.data.id)
    message.success('批量重命名任务已创建')
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '创建批量重命名任务失败')
  } finally {
    state.creating = false
  }
}

async function handleCreateYwTask() {
  if (!ywForm.fromYwlx.trim() || !ywForm.toYwlx.trim()) {
    message.warning('请填写业务类型')
    return
  }

  if (!ywForm.fromConnection.trim() || !ywForm.toConnection.trim()) {
    message.warning('请填写连接信息')
    return
  }

  if (!ywForm.ywName.trim()) {
    message.warning('请填写业务名称')
    return
  }

  if (!ywForm.userId.trim()) {
    message.warning('请填写用户ID')
    return
  }

  if (!ywForm.webApi.trim()) {
    message.warning('请填写WebApi')
    return
  }

  state.creating = true

  try {
    const response = await createYwTask({
      fromYwlx: ywForm.fromYwlx.trim(),
      toYwlx: ywForm.toYwlx.trim(),
      fromConnection: ywForm.fromConnection.trim(),
      toConnection: ywForm.toConnection.trim(),
      ywName: ywForm.ywName.trim(),
      userId: ywForm.userId.trim(),
      webApi: ywForm.webApi.trim(),
    })

    upsertTask(response.data.data)
    await getSignalRConnection()?.invoke('SubscribeTask', response.data.data.id)
    message.success('业务任务已创建')
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '创建业务任务失败')
  } finally {
    state.creating = false
  }
}

async function handleDownloadYwTask(taskId: string) {
  try {
    const response = await downloadYwTaskResult(taskId)
    const blob = new Blob([response.data], { type: 'application/zip' })
    const url = window.URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = `yw_task_${taskId}_${new Date().getTime()}.zip`
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    window.URL.revokeObjectURL(url)
    message.success('下载成功')
  } catch (error: any) {
    console.error('下载失败:', error)
    message.error(error?.response?.data?.message || error?.message || '下载失败')
  }
}

async function handleCancelTask(taskId: string) {
  try {
    await cancelTask(taskId)
    message.success('已发送取消请求')
  } catch (error) {
    console.error(error)
    message.error('取消任务失败')
  }
}

function statusColor(status: ToolboxTaskItem['status']) {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Failed':
      return 'error'
    case 'Cancelled':
      return 'default'
    case 'Running':
      return 'processing'
    default:
      return 'warning'
  }
}

async function bindSignalR() {
  const connection = await ensureSignalRConnection()

  connection.off('TaskCreated')
  connection.off('TaskUpdated')
  connection.off('TaskCompleted')
  connection.off('TaskCancelled')
  connection.off('TaskFailed')

  connection.on('TaskCreated', (task: ToolboxTaskItem) => {
    upsertTask(task)
  })

  connection.on('TaskUpdated', (progress: TaskProgressMessage) => {
    applyProgress(progress)
  })

  connection.on('TaskCompleted', (task: ToolboxTaskItem) => {
    upsertTask(task)
  })

  connection.on('TaskCancelled', (task: ToolboxTaskItem) => {
    upsertTask(task)
  })

  connection.on('TaskFailed', (payload: { id: string; errorMessage: string }) => {
    const task = taskMap.value.get(payload.id)

    if (task) {
      task.status = 'Failed'
      task.errorMessage = payload.errorMessage
      task.currentStep = '任务失败'
    }
  })

  await connection.invoke('SubscribeDashboard')
}

async function initTaskCenter() {
  await bindSignalR()
  await loadTasks()

  for (const task of state.tasks) {
    if (task.status === 'Pending' || task.status === 'Running') {
      await getSignalRConnection()?.invoke('SubscribeTask', task.id)
    }
  }
}

async function cleanupTaskCenter() {
  await stopSignalRConnection()
}

const taskStats = computed(() => ({
  total: state.tasks.length,
  running: state.tasks.filter((task) => task.status === 'Running').length,
  completed: state.tasks.filter((task) => task.status === 'Completed').length,
  failed: state.tasks.filter((task) => task.status === 'Failed' || task.status === 'Cancelled').length,
}))

export function useTaskCenter() {
  return {
    createForm,
    renameForm,
    ywForm,
    state,
    taskStats,
    loadTasks,
    handleCreateTask,
    handleCreateRenameTask,
    handleCreateYwTask,
    handleDownloadYwTask,
    handleCancelTask,
    statusColor,
    initTaskCenter,
    cleanupTaskCenter,
  }
}
