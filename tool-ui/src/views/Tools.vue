<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { toolboxTools } from '@/data/tools'

const route = useRoute()
const router = useRouter()

const groupedTools = computed(() => {
  const groups = new Map<string, typeof toolboxTools>()

  for (const tool of toolboxTools) {
    const existing = groups.get(tool.category) || []
    existing.push(tool)
    groups.set(tool.category, existing)
  }

  return Array.from(groups.entries()).map(([category, tools]) => ({ category, tools }))
})

const activeToolRoute = computed(() => {
  return toolboxTools.find((tool) => route.path === tool.route)?.route || ''
})

const activeTool = computed(() => {
  return toolboxTools.find((tool) => tool.route === activeToolRoute.value) || null
})
</script>

<template>
  <div class="tools-workspace">
    <aside class="tools-workspace__sidebar panel-card">
      <div class="tools-workspace__sidebar-header">
        <p class="page-eyebrow">Tool Center</p>
        <h2>工具中心</h2>
        <p>从左侧子目录选择工具，右侧显示对应说明和操作内容。</p>
      </div>

      <div class="tools-workspace__sidebar-scroll">
        <div class="tools-nav-group-list">
          <section v-for="group in groupedTools" :key="group.category" class="tools-nav-group">
            <div class="tools-nav-group__title">{{ group.category }}</div>
            <div class="tools-nav-list">
              <button
                v-for="tool in group.tools"
                :key="tool.key"
                type="button"
                class="tools-nav-item"
                :class="{ 'is-active': activeToolRoute === tool.route }"
                @click="router.push(tool.route)"
              >
                <div class="tools-nav-item__main">
                  <div class="tool-icon-chip tool-icon-chip--small">{{ tool.icon }}</div>
                  <strong>{{ tool.title }}</strong>
                </div>
                <span>{{ tool.badge }}</span>
              </button>
            </div>
          </section>
        </div>
      </div>
    </aside>

    <section class="tools-workspace__content panel-card">
      <div class="tools-workspace__content-header">
        <div>
          <p class="page-eyebrow">全部工具说明</p>
          <h2>{{ activeTool ? activeTool.title : '选择一个工具' }}</h2>
          <p>
            {{
              activeTool
                ? activeTool.summary
                : '左侧列出所有已接入工具。点击任意工具后，在这里查看对应说明和操作界面。'
            }}
          </p>
        </div>

        <div v-if="activeTool" class="tool-tag-row">
          <span v-for="tag in activeTool.tags" :key="tag" class="tool-mini-tag">{{ tag }}</span>
        </div>
      </div>

      <div class="tools-workspace__content-scroll">
        <router-view />
      </div>
    </section>
  </div>
</template>
