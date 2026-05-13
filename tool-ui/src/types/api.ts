export interface ApiResponse<T = any> {
  code: number
  data: T
  message: string
  success: boolean
}

export interface ApiError {
  code: number
  message: string
  details?: any
}

export interface ApiListResponse<T = any> {
  list: T[]
  total: number
  current: number
  pageSize: number
}
