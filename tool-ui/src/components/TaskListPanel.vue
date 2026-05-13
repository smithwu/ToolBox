<script setup lang="ts">
import type { ToolboxTaskItem } from '@/types/task'
import { downloadYwTaskResult } from '@/api/tasks'
import { message } from 'antdv-next'

defineProps<{
  loading: boolean
  tasks: ToolboxTaskItem[]
  title?: string
  emptyDescription?: string
  statusColor: (status: ToolboxTaskItem['status']) => string
}>()

const emit = defineEmits<{
  cancel: [taskId: string]
  refresh: []
}>()

async function handleDownload(taskId: string) {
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
    message.error(error?.response?.data?.message || '下载失败')
  }
}
</script>

<template>
  <a-card :bordered="false" class="panel-card task-panel">
    <template #title>{{ title || '任务列表' }}</template>
    <template #extra>
      <a-button @click="emit('refresh')">刷新</a-button>
    </template>

    <a-spin :spinning="loading">
      <a-empty v-if="tasks.length === 0" :description="emptyDescription || '暂无任务'" />

      <div v-else class="task-list">
        <div v-for="task in tasks" :key="task.id" class="task-item">
          <div class="task-item__header">
            <div>
              <div class="task-item__title-row">
                <h3>{{ task.name }}</h3>
                <a-tag :color="statusColor(task.status)">{{ task.status }}</a-tag>
              </div>
              <p>{{ task.currentStep || '等待执行' }}</p>
            </div>

            <div class="task-item__actions">
              <a-button
                v-if="task.status === 'Completed' && task.type === 'YwTask'"
                type="primary"
                @click="handleDownload(task.id)"
              >
                下载结果
              </a-button>
              <a-button
                v-if="task.status === 'Running' || task.status === 'Pending'"
                danger
                @click="emit('cancel', task.id)"
              >
                取消任务
              </a-button>
            </div>
          </div>

          <a-progress :percent="task.progress" :status="task.status === 'Failed' ? 'exception' : undefined" />

          <div class="task-item__meta">
            <span>任务 ID：{{ task.id }}</span>
            <span>创建时间：{{ new Date(task.createdAt).toLocaleString() }}</span>
            <span v-if="task.result && task.type === 'YwTask'">结果：压缩包已生成</span>
            <span v-else-if="task.result">结果：{{ task.result }}</span>
            <span v-if="task.errorMessage">错误：{{ task.errorMessage }}</span>
          </div>
        </div>
      </div>
    </a-spin>
  </a-card>
</template>
