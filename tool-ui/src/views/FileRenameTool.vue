<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import PathPicker from '@/components/PathPicker.vue'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'

const {
  renameForm,
  state,
  loadTasks,
  handleCreateRenameTask,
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
      <template #title>批量重命名</template>

      <p class="tool-detail__description">
        为指定目录中的文件按规则统一重命名，适合素材整理、导出文件归档和批处理准备。
      </p>

      <a-form layout="vertical">
        <a-form-item label="目录路径">
          <PathPicker v-model="renameForm.directoryPath" title="选择批量重命名目录" />
        </a-form-item>

        <a-form-item label="匹配模式">
          <a-input v-model:value="renameForm.searchPattern" placeholder="例如：*.jpg 或 *" />
        </a-form-item>

        <a-form-item label="文件名前缀">
          <a-input v-model:value="renameForm.prefix" placeholder="例如：holiday" />
        </a-form-item>

        <a-form-item label="起始序号">
          <a-input-number
            v-model:value="renameForm.startIndex"
            :min="1"
            :max="999999"
            style="width: 100%"
          />
        </a-form-item>

        <a-alert
          type="info"
          show-icon
          class="rename-alert"
          message="路径统一使用 / 传输与展示，后端会自动转换为当前系统可执行路径。"
        />

        <a-button type="primary" :loading="state.creating" @click="handleCreateRenameTask">
          执行批量重命名
        </a-button>
      </a-form>
    </a-card>

    <TaskListPanel
      title="相关任务"
      empty-description="还没有批量重命名任务"
      :loading="state.loading"
      :tasks="state.tasks"
      :status-color="statusColor"
      @cancel="handleCancelTask"
      @refresh="loadTasks"
    />
  </div>
</template>
