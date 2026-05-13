export interface User {
  id: number
  username: string
  email: string
  avatar?: string
  role: UserRole
  createdAt: string
  updatedAt: string
}

export type UserRole = 'admin' | 'user' | 'guest'

export interface LoginParams {
  password: string
}

export interface LoginResponse {
  token: string
  expiresIn: number
}
