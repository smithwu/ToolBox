<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { toolboxTools } from '@/data/tools'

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
</script>

<template>
  <div class="tool-detail-stack tool-detail-stack--compact">
    <a-card :bordered="false" class="panel-card panel-card--flat">
      <template #title>全部工具说明</template>

      <div class="tool-group-stack">
        <section v-for="group in groupedTools" :key="group.category" class="tool-group-block">
          <div class="tool-group-block__header">
            <strong>{{ group.category }}</strong>
            <span>{{ group.tools.length }} 个工具</span>
          </div>

          <div class="tool-summary-list">
            <button
              v-for="tool in group.tools"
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
              <p>{{ tool.description }}</p>
            </button>
          </div>
        </section>
      </div>
    </a-card>
  </div>
</template>
