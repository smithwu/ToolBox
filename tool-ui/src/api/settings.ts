import http from './http'
import type { ApiResponse } from '@/types'
import type { FileSystemAccessScope } from '@/types/settings'

export interface UpdatePasswordRequest {
  oldPassword: string
  newPassword: string
}

export interface SettingsResponse {
  appSettings: Record<string, string>
  fileSystemAccess: FileSystemAccessScope
}

export function getSettings() {
  return http.get<ApiResponse<SettingsResponse>>('/settings')
}

export function updatePassword(payload: UpdatePasswordRequest) {
  return http.put<ApiResponse<{ updated: boolean }>>('/settings/password', payload)
}
