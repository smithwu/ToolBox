<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'

const {
  createForm,
  state,
  loadTasks,
  handleCreateTask,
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
</script>

<template>
  <div class="tool-detail-stack">
    <a-card :bordered="false" class="panel-card">
      <template #title>示例任务</template>

      <p class="tool-detail__description">
        创建一个模拟长任务，验证任务调度、实时推送、进度更新和取消链路是否正常。
      </p>

      <a-form layout="vertical">
        <a-form-item label="任务名称">
          <a-input v-model:value="createForm.name" placeholder="输入任务名称" />
        </a-form-item>

        <a-form-item label="任务时长（秒）">
          <a-input-number
            v-model:value="createForm.durationSeconds"
            :min="3"
            :max="120"
            style="width: 100%"
          />
        </a-form-item>

        <a-button type="primary" :loading="state.creating" @click="handleCreateTask">
          创建并执行
        </a-button>
      </a-form>
    </a-card>

    <TaskListPanel
      title="任务记录"
      empty-description="还没有示例任务"
      :loading="state.loading"
      :tasks="state.tasks"
      :status-color="statusColor"
      @cancel="handleCancelTask"
      @refresh="loadTasks"
    />
  </div>
</template>
