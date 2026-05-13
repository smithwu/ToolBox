import type { RouteRecordRaw } from 'vue-router'

export interface RouteMeta {
  title?: string
  icon?: string
  requiresAuth?: boolean
  roles?: string[]
  keepAlive?: boolean
  hidden?: boolean
}

export type AppRouteRecordRaw = RouteRecordRaw & {
  meta?: RouteMeta
}
