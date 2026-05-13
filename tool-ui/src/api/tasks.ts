import http from './http'
import type { ApiResponse } from '@/types'
import type {
  CreateDemoTaskRequest,
  CreateFileRenameTaskRequest,
  CreateYwTaskRequest,
  ToolboxTaskItem,
} from '@/types/task'

export function getTasks() {
  return http.get<ApiResponse<ToolboxTaskItem[]>>('/tasks')
}

export function createDemoTask(payload: CreateDemoTaskRequest) {
  return http.post<ApiResponse<ToolboxTaskItem>>('/tasks/demo', payload)
}

export function createFileRenameTask(payload: CreateFileRenameTaskRequest) {
  return http.post<ApiResponse<ToolboxTaskItem>>('/tasks/file-rename', payload)
}

export function createYwTask(payload: CreateYwTaskRequest) {
  return http.post<ApiResponse<ToolboxTaskItem>>('/tasks/create-yw-task', payload)
}

export function cancelTask(taskId: string) {
  return http.delete<ApiResponse<{ taskId: string }>>(`/tasks/${taskId}`)
}

export function downloadYwTaskResult(taskId: string) {
  return http.get(`/tasks/${taskId}/download`, {
    responseType: 'blob',
  })
}
