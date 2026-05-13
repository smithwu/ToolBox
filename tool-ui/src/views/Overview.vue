<script setup lang="ts">
import { computed, onMounted, onUnmounted, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { getSettings } from '@/api/settings'
import TaskListPanel from '@/components/TaskListPanel.vue'
import { useTaskCenter } from '@/composables/useTaskCenter'
import { toolboxTools } from '@/data/tools'
import type { FileSystemAccessScope } from '@/types/settings'

const router = useRouter()
const {
  state,
  taskStats,
  loadTasks,
  handleCancelTask,
  statusColor,
  initTaskCenter,
  cleanupTaskCenter,
} = useTaskCenter()

const recentTools = toolboxTools.slice(1, 4)
const visibleTasks = computed(() => state.tasks.slice(0, 5))

const settingsState = reactive({
  accessScope: null as FileSystemAccessScope | null,
})

const systemStatusItems = computed(() => [
  {
    label: '工具目录',
    value: `${toolboxTools.length} 个`,
    description: '已整理到工具中心统一访问。',
  },
  {
    label: '任务链路',
    value: taskStats.value.running > 0 ? '运行中' : '空闲',
    description: '支持实时订阅、状态更新和取消。',
  },
  {
    label: '文件系统访问',
    value: settingsState.accessScope ? '已配置' : '加载中',
    description: '目录访问范围受服务端策略控制。',
  },
])

async function loadAccessScope() {
  try {
    const response = await getSettings()
    settingsState.accessScope = response.data.data.fileSystemAccess
  } catch (error) {
    console.error(error)
  }
}

onMounted(async () => {
  await initTaskCenter()
  await loadAccessScope()
})

onUnmounted(async () => {
  await cleanupTaskCenter()
})
</script>

<template>
  <div class="overview-workspace">
    <section class="overview-workspace__summary panel-card">
      <div class="overview-workspace__summary-header">
        <div>
          <p class="page-eyebrow">Overview</p>
          <h2>总览</h2>
          <p>查看工具入口、系统状态和最近任务，保持一屏内完成判断与跳转。</p>
        </div>

        <a-button type="primary" @click="router.push('/tools')">进入工具中心</a-button>
      </div>

      <div class="overview-workspace__summary-scroll">
        <section class="stats-grid stats-grid--compact">
          <article class="metric-card">
            <span>工具总数</span>
            <strong>{{ toolboxTools.length }}</strong>
            <p>已接入文件、任务和基础路径能力。</p>
          </article>

          <article class="metric-card">
            <span>运行中任务</span>
            <strong>{{ taskStats.running }}</strong>
            <p>执行中的任务可进入监控页查看。</p>
          </article>

          <article class="metric-card">
            <span>已完成任务</span>
            <strong>{{ taskStats.completed }}</strong>
            <p>完成记录会保留在任务列表中。</p>
          </article>

          <article class="metric-card">
            <span>异常任务</span>
            <strong>{{ taskStats.failed }}</strong>
            <p>失败或取消任务会展示错误信息。</p>
          </article>
        </section>

        <a-card :bordered="false" class="panel-card panel-card--flat">
          <template #title>快捷入口</template>

          <div class="shortcut-grid">
            <button type="button" class="shortcut-card" @click="router.push('/tools')">
              <div class="shortcut-card__icon">Tl</div>
              <strong>打开工具中心</strong>
              <p>按分类查看所有工具，并进入具体操作。</p>
            </button>

            <button type="button" class="shortcut-card" @click="router.push('/tools/task-monitor')">
              <div class="shortcut-card__icon">Go</div>
              <strong>查看任务监控</strong>
              <p>实时查看任务状态、进度与异常信息。</p>
            </button>

            <button type="button" class="shortcut-card" @click="router.push('/tools/file-rename')">
              <div class="shortcut-card__icon">Aa</div>
              <strong>执行批量重命名</strong>
              <p>直接进入目录选择和命名规则设置。</p>
            </button>
          </div>
        </a-card>

        <a-card :bordered="false" class="panel-card panel-card--flat">
          <template #title>最近关注工具</template>

          <div class="tool-summary-list">
            <button
              v-for="tool in recentTools"
              :key="tool.key"
              type="button"
              class="tool-summary-item"
              @click="router.push(tool.route)"
            >
              <div class="tool-summary-item__header">
                <div class="tool-card__title-wrap">
                  <div class="tool-icon-chip">{{ tool.icon }}</div>
                  <div>
                    <strong>{{ tool.title }}</strong>
                    <span>{{ tool.badge }}</span>
                  </div>
                </div>
              </div>
              <p>{{ tool.summary }}</p>
            </button>
          </div>
        </a-card>
      </div>
    </section>

    <section class="overview-workspace__details panel-card">
      <div class="overview-workspace__details-header">
        <div>
          <p class="page-eyebrow">System</p>
          <h2>状态与任务</h2>
          <p>右侧区域集中展示系统摘要和最近任务，内容超出时仅在自身区域滚动。</p>
        </div>
      </div>

      <div class="overview-workspace__details-scroll">
        <a-card :bordered="false" class="panel-card panel-card--flat">
          <template #title>系统状态</template>

          <div class="status-stack">
            <article v-for="item in systemStatusItems" :key="item.label" class="status-row-card">
              <div>
                <span>{{ item.label }}</span>
                <strong>{{ item.value }}</strong>
              </div>
              <p>{{ item.description }}</p>
            </article>
          </div>
        </a-card>

        <a-card :bordered="false" class="panel-card panel-card--flat">
          <template #title>系统摘要</template>

          <div class="info-stack">
            <div class="info-row">
              <span>系统名称</span>
              <strong>工具箱</strong>
            </div>
            <div class="info-row">
              <span>最近任务总数</span>
              <strong>{{ taskStats.total }}</strong>
            </div>
            <div class="info-row" v-if="settingsState.accessScope">
              <span>运行环境</span>
              <strong>{{ settingsState.accessScope.operatingSystem }}</strong>
            </div>
            <div class="info-row" v-if="settingsState.accessScope">
              <span>允许访问目录</span>
              <strong>{{ settingsState.accessScope.allowedRoots.length }}</strong>
            </div>
            <a-alert
              v-if="settingsState.accessScope"
              type="info"
              show-icon
              :message="settingsState.accessScope.policySummary"
            />
          </div>
        </a-card>

        <TaskListPanel
          title="最近任务"
          empty-description="还没有任务，先到工具中心创建一个工具任务"
          :loading="state.loading"
          :tasks="visibleTasks"
          :status-color="statusColor"
          @cancel="handleCancelTask"
          @refresh="loadTasks"
        />
      </div>
    </section>
  </div>
</template>
