import http from './http'
import type { ApiResponse } from '@/types'
import type {
  FileSystemDrive,
  FileSystemListResult,
  FileSystemShortcut,
  FileSystemValidationResult,
} from '@/types/filesystem'

export function getFileSystemDrives() {
  return http.get<ApiResponse<FileSystemDrive[]>>('/fs/drives')
}

export function getFileSystemShortcuts() {
  return http.get<ApiResponse<FileSystemShortcut[]>>('/fs/shortcuts')
}

export function listFileSystemDirectory(path: string) {
  return http.get<ApiResponse<FileSystemListResult>>('/fs/list', {
    params: { path },
  })
}

export function validateFileSystemPath(path: string, expectedType: 'file' | 'directory') {
  return http.post<ApiResponse<FileSystemValidationResult>>('/fs/validate', {
    path,
    expectedType,
  })
}
