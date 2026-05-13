<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'

const {
  ywForm,
  state,
  loadTasks,
  handleCreateYwTask,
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
      <template #title>业务任务创建</template>

      <p class="tool-detail__description">
        根据业务类型、连接信息和业务名称生成业务任务，任务完成后可下载包含配置文件的压缩包。
      </p>

      <a-form layout="vertical">
        <a-form-item label="源业务类型">
          <a-input v-model:value="ywForm.fromYwlx" placeholder="请输入源业务类型" />
        </a-form-item>

        <a-form-item label="目标业务类型">
          <a-input v-model:value="ywForm.toYwlx" placeholder="请输入目标业务类型" />
        </a-form-item>

        <a-form-item label="源连接信息">
          <a-textarea
            v-model:value="ywForm.fromConnection"
            placeholder="请输入源连接信息"
            :rows="3"
          />
        </a-form-item>

        <a-form-item label="目标连接信息">
          <a-textarea
            v-model:value="ywForm.toConnection"
            placeholder="请输入目标连接信息"
            :rows="3"
          />
        </a-form-item>

        <a-form-item label="业务名称">
          <a-input v-model:value="ywForm.ywName" placeholder="请输入业务名称" />
        </a-form-item>

        <a-form-item label="用户ID">
          <a-input v-model:value="ywForm.userId" placeholder="请输入用户ID" />
        </a-form-item>

        <a-form-item label="WebApi">
          <a-input v-model:value="ywForm.webApi" placeholder="请输入WebApi地址" />
        </a-form-item>

        <a-alert
          type="info"
          show-icon
          class="rename-alert"
          message="任务完成后，可在任务列表中点击下载按钮获取包含配置文件的压缩包。"
        />

        <a-button type="primary" :loading="state.creating" @click="handleCreateYwTask">
          创建业务任务
        </a-button>
      </a-form>
    </a-card>

    <TaskListPanel
      title="相关任务"
      empty-description="还没有业务任务"
      :loading="state.loading"
      :tasks="state.tasks"
      :status-color="statusColor"
      @cancel="handleCancelTask"
      @refresh="loadTasks"
    />
  </div>
</template>
