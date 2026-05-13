<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { clearToken } from '@/utils/auth'

const route = useRoute()
const router = useRouter()

const menus = [
  { key: '/overview', label: '总览', description: '查看工具和系统摘要', icon: 'Ov' },
  { key: '/tools', label: '工具中心', description: '浏览所有工具入口', icon: 'Tl' },
  { key: '/settings', label: '设置', description: '管理系统配置', icon: 'St' },
]

const selectedKey = computed(() => {
  const current = menus.find((menu) => route.path === menu.key || route.path.startsWith(`${menu.key}/`))
  return current?.key || '/overview'
})

const pageTitle = computed(() => (route.meta.title as string) || '工具箱')

function handleMenuClick(path: string) {
  router.push(path)
}

function handleLogout() {
  clearToken()
  window.location.href = '/'
}
</script>

<template>
  <div class="main-layout">
    <aside class="main-layout__sidebar">
      <div class="main-layout__brand">
        <div class="main-layout__brand-icon">工具</div>
        <div>
          <strong>工具箱</strong>
          <p>统一管理常用工具与任务操作</p>
        </div>
      </div>

      <nav class="main-layout__nav">
        <button
          v-for="menu in menus"
          :key="menu.key"
          type="button"
          class="main-layout__nav-item"
          :class="{ 'is-active': selectedKey === menu.key }"
          @click="handleMenuClick(menu.key)"
        >
          <div class="main-layout__nav-icon">{{ menu.icon }}</div>
          <div>
            <strong>{{ menu.label }}</strong>
            <span>{{ menu.description }}</span>
          </div>
        </button>
      </nav>

      <div class="main-layout__footer">
        <a-button block danger @click="handleLogout">退出登录</a-button>
      </div>
    </aside>

    <main class="main-layout__content">
      <header class="main-layout__content-header">
        <div>
          <p class="main-layout__content-label">工具箱</p>
          <h1>{{ pageTitle }}</h1>
        </div>
      </header>

      <div class="main-layout__content-body">
        <router-view />
      </div>
    </main>
  </div>
</template>

<style scoped>
.main-layout {
  height: 100vh;
  display: grid;
  grid-template-columns: 260px minmax(0, 1fr);
  background: linear-gradient(180deg, #f3f7fc 0%, #eef4fb 100%);
  overflow: hidden;
}

.main-layout__sidebar {
  display: flex;
  flex-direction: column;
  gap: 24px;
  padding: 28px 22px;
  background: linear-gradient(180deg, rgba(255, 255, 255, 0.98), rgba(248, 251, 255, 0.94));
  border-right: 1px solid rgba(15, 23, 42, 0.06);
  min-height: 0;
  overflow-y: auto;
}

.main-layout__brand {
  display: flex;
  align-items: center;
  gap: 14px;
}

.main-layout__brand-icon {
  width: 52px;
  height: 44px;
  border-radius: 14px;
  display: grid;
  place-items: center;
  background: linear-gradient(135deg, #1677ff, #4096ff);
  color: #fff;
  font-size: 14px;
  font-weight: 700;
}

.main-layout__brand strong {
  display: block;
  color: #0f172a;
}

.main-layout__brand p {
  margin: 4px 0 0;
  color: #64748b;
  font-size: 12px;
}

.main-layout__nav {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.main-layout__nav-item {
  text-align: left;
  padding: 12px 14px;
  border: 1px solid rgba(15, 23, 42, 0.06);
  border-radius: 14px;
  background: transparent;
  color: #334155;
  cursor: pointer;
  display: flex;
  align-items: center;
  gap: 12px;
}

.main-layout__nav-icon {
  flex: 0 0 auto;
  width: 34px;
  height: 34px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  background: rgba(15, 23, 42, 0.05);
  color: #334155;
  font-size: 11px;
  font-weight: 700;
}

.main-layout__nav-item strong {
  display: block;
  font-size: 15px;
}

.main-layout__nav-item span {
  font-size: 12px;
  color: #64748b;
}

.main-layout__nav-item:hover,
.main-layout__nav-item.is-active {
  border-color: rgba(22, 119, 255, 0.28);
  background: rgba(22, 119, 255, 0.08);
  color: #1677ff;
}

.main-layout__nav-item:hover .main-layout__nav-icon,
.main-layout__nav-item.is-active .main-layout__nav-icon {
  background: rgba(22, 119, 255, 0.14);
  color: #1677ff;
}

.main-layout__footer {
  margin-top: auto;
}

.main-layout__content {
  min-width: 0;
  min-height: 0;
  padding: 20px 24px 32px;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
}

.main-layout__content-header {
  margin-bottom: 12px;
}

.main-layout__content-body {
  min-height: 0;
  flex: 1;
}

.main-layout__content-label {
  margin: 0 0 6px;
  color: #1677ff;
  font-size: 13px;
  font-weight: 600;
}

.main-layout__content-header h1 {
  margin: 0;
  color: #0f172a;
  font-size: 30px;
}

@media (max-width: 960px) {
  .main-layout {
    grid-template-columns: 1fr;
  }

  .main-layout__sidebar {
    border-right: 0;
    border-bottom: 1px solid rgba(15, 23, 42, 0.06);
  }

  .main-layout__content {
    padding: 16px 16px 24px;
  }
}
</style>
