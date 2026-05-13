import http from './http'
import type { ApiResponse } from '@/types'

export interface LoginApiResponse {
  token: string
  expiresIn: number
}

export function login(password: string) {
  return http.post<ApiResponse<LoginApiResponse>>('/auth/login', { password })
}

export function verifyToken() {
  return http.get<ApiResponse<{ valid: boolean }>>('/auth/verify')
}
