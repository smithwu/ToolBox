export type ToolboxTaskStatus = 'Pending' | 'Running' | 'Completed' | 'Failed' | 'Cancelled'

export interface ToolboxTaskItem {
  id: string
  name: string
  type: string
  status: ToolboxTaskStatus
  progress: number
  currentStep: string
  result?: string | null
  errorMessage?: string | null
  createdAt: string
  startedAt?: string | null
  completedAt?: string | null
}

export interface CreateDemoTaskRequest {
  name: string
  durationSeconds: number
}

export interface CreateFileRenameTaskRequest {
  directoryPath: string
  searchPattern: string
  prefix: string
  startIndex: number
}

export interface CreateYwTaskRequest {
  fromYwlx: string
  toYwlx: string
  fromConnection: string
  toConnection: string
  ywName: string
  userId: string
  webApi: string
}

export interface TaskProgressMessage {
  taskId: string
  taskName: string
  status: ToolboxTaskStatus
  percentage: number
  currentStep: string
  message: string
  timestamp: string
}
