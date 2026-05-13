<script setup lang="ts">
import { computed, onMounted, onUnmounted } from 'vue'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'

const {
  state,
  taskStats,
  loadTasks,
  handleCancelTask,
  statusColor,
  initTaskCenter,
  cleanupTaskCenter,
} = useTaskCenter()

const latestTasks = computed(() => state.tasks)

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
      <template #title>任务监控</template>

      <div class="stats-grid stats-grid--compact">
        <article class="metric-card">
          <span>总任务</span>
          <strong>{{ taskStats.total }}</strong>
        </article>
        <article class="metric-card">
          <span>运行中</span>
          <strong>{{ taskStats.running }}</strong>
        </article>
        <article class="metric-card">
          <span>已完成</span>
          <strong>{{ taskStats.completed }}</strong>
        </article>
        <article class="metric-card">
          <span>失败 / 取消</span>
          <strong>{{ taskStats.failed }}</strong>
        </article>
      </div>
    </a-card>

    <TaskListPanel
      title="全部任务"
      empty-description="还没有任务记录"
      :loading="state.loading"
      :tasks="latestTasks"
      :status-color="statusColor"
      @cancel="handleCancelTask"
      @refresh="loadTasks"
    />
  </div>
</template>
