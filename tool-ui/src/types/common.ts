export interface Pagination {
  current: number
  pageSize: number
  total: number
}

export type Status = 'pending' | 'success' | 'error' | 'warning'

export interface SelectOption {
  label: string
  value: string | number
  disabled?: boolean
}

export type Nullable<T> = T | null

export type Optional<T> = T | undefined
