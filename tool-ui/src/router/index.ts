import { createRouter, createWebHistory } from 'vue-router'
import type { RouteRecordRaw } from 'vue-router'
import { isAuthenticated } from '@/utils/auth'
import MainLayout from '@/components/MainLayout.vue'

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    name: 'Home',
    component: () => import('../views/Home.vue'),
  },
  {
    path: '/',
    component: MainLayout,
    meta: {
      requiresAuth: true,
    },
    children: [
      {
        path: 'overview',
        name: 'Overview',
        component: () => import('../views/Overview.vue'),
        meta: {
          title: '总览',
        },
      },
      {
        path: 'tools',
        name: 'Tools',
        component: () => import('../views/Tools.vue'),
        meta: {
          title: '工具中心',
        },
        children: [
          {
            path: '',
            name: 'ToolsLanding',
            component: () => import('../views/ToolsLanding.vue'),
            meta: {
              title: '工具中心',
            },
          },
          {
            path: 'yw-task',
            name: 'YwTaskTool',
            component: () => import('../views/YwTaskTool.vue'),
            meta: {
              title: '业务任务创建',
            },
          },
          {
            path: 'file-rename',
            name: 'FileRenameTool',
            component: () => import('../views/FileRenameTool.vue'),
            meta: {
              title: '批量重命名',
            },
          },
          {
            path: 'task-demo',
            name: 'TaskDemoTool',
            component: () => import('../views/TaskDemoTool.vue'),
            meta: {
              title: '示例任务',
            },
          },
          {
            path: 'task-monitor',
            name: 'TaskMonitor',
            component: () => import('../views/TaskMonitor.vue'),
            meta: {
              title: '任务监控',
            },
          },
        ],
      },
      {
        path: 'settings',
        name: 'Settings',
        component: () => import('../views/Settings.vue'),
        meta: {
          title: '设置',
        },
      },
    ],
  },
  {
    path: '/dashboard',
    redirect: '/overview',
  },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

router.beforeEach((to) => {
  if (to.meta.requiresAuth && !isAuthenticated()) {
    return '/'
  }

  if (to.path === '/' && isAuthenticated()) {
    return '/overview'
  }

  return true
})

export default router
