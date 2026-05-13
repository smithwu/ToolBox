export interface FileSystemDrive {
  name: string
  path: string
  type: string
  label: string
}

export interface FileSystemShortcut {
  label: string
  path: string
  type: string
}

export interface FileSystemEntry {
  name: string
  path: string
  type: 'file' | 'directory'
  size?: number | null
  extension?: string | null
  modifiedAt: string
  hasChildren?: boolean | null
}

export interface FileSystemListResult {
  path: string
  parentPath?: string | null
  directories: FileSystemEntry[]
  files: FileSystemEntry[]
}

export interface FileSystemValidationResult {
  path: string
  exists: boolean
  type: string
  readable: boolean
  writable: boolean
}
