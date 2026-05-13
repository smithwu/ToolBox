<script setup lang="ts">
import { computed, reactive, watch } from 'vue'
import { message } from 'antdv-next'
import {
  getFileSystemDrives,
  getFileSystemShortcuts,
  listFileSystemDirectory,
  validateFileSystemPath,
} from '@/api/filesystem'
import type { FileSystemDrive, FileSystemEntry, FileSystemShortcut } from '@/types/filesystem'

const RECENT_PATHS_KEY = 'toolbox_recent_paths'
const FAVORITE_PATHS_KEY = 'toolbox_favorite_paths'
const MAX_RECENT_PATHS = 8

const props = withDefaults(
  defineProps<{
    modelValue: string
    mode?: 'directory' | 'file'
    title?: string
    placeholder?: string
  }>(),
  {
    mode: 'directory',
    title: '选择路径',
    placeholder: '请输入或选择路径',
  },
)

const emit = defineEmits<{
  'update:modelValue': [value: string]
}>()

const state = reactive({
  open: false,
  loading: false,
  drives: [] as FileSystemDrive[],
  shortcuts: [] as FileSystemShortcut[],
  currentPath: '',
  draftPath: '',
  keyword: '',
  directories: [] as FileSystemEntry[],
  files: [] as FileSystemEntry[],
  selectedPath: '',
  recentPaths: [] as string[],
  favoritePaths: [] as string[],
})

const entries = computed(() => {
  const sourceEntries =
    props.mode === 'directory' ? state.directories : [...state.directories, ...state.files]

  const keyword = state.keyword.trim().toLowerCase()

  if (!keyword) {
    return sourceEntries
  }

  return sourceEntries.filter((entry) => entry.name.toLowerCase().includes(keyword))
})

const breadcrumbItems = computed(() => buildBreadcrumbs(state.currentPath))

const isSelectedPathFavorite = computed(() =>
  Boolean(state.selectedPath && state.favoritePaths.includes(state.selectedPath)),
)

watch(
  () => props.modelValue,
  (value) => {
    state.draftPath = value
    state.selectedPath = value
  },
  { immediate: true },
)

function readStoredPaths(key: string) {
  try {
    const rawValue = localStorage.getItem(key)

    if (!rawValue) {
      return []
    }

    const parsed = JSON.parse(rawValue)
    return Array.isArray(parsed) ? parsed.filter((item): item is string => typeof item === 'string') : []
  } catch {
    return []
  }
}

function writeStoredPaths(key: string, paths: string[]) {
  localStorage.setItem(key, JSON.stringify(paths))
}

function loadStoredState() {
  state.recentPaths = readStoredPaths(RECENT_PATHS_KEY)
  state.favoritePaths = readStoredPaths(FAVORITE_PATHS_KEY)
}

function rememberRecentPath(path: string) {
  const nextPaths = [path, ...state.recentPaths.filter((item) => item !== path)].slice(0, MAX_RECENT_PATHS)
  state.recentPaths = nextPaths
  writeStoredPaths(RECENT_PATHS_KEY, nextPaths)
}

function toggleFavoritePath(path: string) {
  if (!path) {
    return
  }

  if (state.favoritePaths.includes(path)) {
    state.favoritePaths = state.favoritePaths.filter((item) => item !== path)
  } else {
    state.favoritePaths = [path, ...state.favoritePaths]
  }

  writeStoredPaths(FAVORITE_PATHS_KEY, state.favoritePaths)
}

function buildBreadcrumbs(path: string) {
  if (!path) {
    return [] as Array<{ label: string; path: string }>
  }

  const normalizedPath = path.replace(/\/+$/, '')

  if (/^[A-Za-z]:$/.test(normalizedPath)) {
    return [{ label: normalizedPath, path: normalizedPath + '/' }]
  }

  if (/^[A-Za-z]:\//.test(path)) {
    const root = path.slice(0, 2) + '/'
    const rest = path.slice(3).split('/').filter(Boolean)
    const items = [{ label: root.replace('/', ''), path: root }]
    let currentPath = root

    for (const segment of rest) {
      currentPath = currentPath + segment + '/'
      items.push({ label: segment, path: currentPath })
    }

    return items
  }

  const parts = path.split('/').filter(Boolean)
  const items = [{ label: '/', path: '/' }]
  let currentPath = '/'

  for (const segment of parts) {
    currentPath = currentPath === '/' ? `/${segment}` : `${currentPath}/${segment}`
    items.push({ label: segment, path: currentPath })
  }

  return items
}

async function openPicker() {
  state.open = true
  state.loading = true
  loadStoredState()

  try {
    const drivesResponse = await getFileSystemDrives()
    const shortcutsResponse = await getFileSystemShortcuts()
    state.drives = drivesResponse.data.data
    state.shortcuts = shortcutsResponse.data.data

    const startPath = props.modelValue || state.drives[0]?.path || ''

    if (!startPath) {
      return
    }

    await loadDirectory(startPath)
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '加载文件系统失败')
  } finally {
    state.loading = false
  }
}

async function loadDirectory(path: string) {
  state.loading = true

  try {
    const response = await listFileSystemDirectory(path)
    state.currentPath = response.data.data.path
    state.draftPath = response.data.data.path
    state.keyword = ''
    state.directories = response.data.data.directories
    state.files = response.data.data.files

    if (props.mode === 'directory') {
      state.selectedPath = response.data.data.path
    }
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '打开目录失败')
  } finally {
    state.loading = false
  }
}

async function handleConfirm() {
  const path = (state.selectedPath || state.draftPath).trim()

  if (!path) {
    message.warning('请选择路径')
    return
  }

  try {
    const response = await validateFileSystemPath(path, props.mode)

    if (!response.data.data.exists) {
      message.warning('所选路径不存在')
      return
    }

    rememberRecentPath(response.data.data.path)
    emit('update:modelValue', response.data.data.path)
    state.open = false
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '路径校验失败')
  }
}

function handleSelectEntry(entry: FileSystemEntry) {
  state.selectedPath = entry.path
  state.draftPath = entry.path
}

async function handleOpenEntry(entry: FileSystemEntry) {
  if (entry.type === 'directory') {
    await loadDirectory(entry.path)
    return
  }

  state.selectedPath = entry.path
  state.draftPath = entry.path
}

async function handleGoParent() {
  const currentDrive = state.drives.find((drive) => state.currentPath.startsWith(drive.path))

  if (!currentDrive) {
    return
  }

  if (state.currentPath === currentDrive.path) {
    return
  }

  const normalized = state.currentPath.replace(/\/$/, '')
  const lastSlashIndex = normalized.lastIndexOf('/')

  if (lastSlashIndex < 0) {
    return
  }

  const parentPath = normalized.slice(0, lastSlashIndex + 1)
  await loadDirectory(parentPath)
}

async function handleValidateManualPath() {
  const path = state.draftPath.trim()

  if (!path) {
    message.warning('请输入路径')
    return
  }

  try {
    const response = await validateFileSystemPath(path, props.mode)
    state.selectedPath = response.data.data.path

    if (props.mode === 'directory' && response.data.data.exists) {
      await loadDirectory(response.data.data.path)
    }

    rememberRecentPath(response.data.data.path)
    message.success('路径可用')
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '路径不可用')
  }
}

async function handleNavigateToPath(path: string) {
  if (!path) {
    return
  }

  state.selectedPath = path
  state.draftPath = path

  try {
    const response = await validateFileSystemPath(path, 'directory')

    if (response.data.data.exists && response.data.data.type === 'directory') {
      await loadDirectory(response.data.data.path)
      return
    }

    message.warning('该路径不是可浏览目录')
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '打开路径失败')
  }
}

function handleUseCurrentDirectory() {
  if (!state.currentPath) {
    return
  }

  state.selectedPath = state.currentPath
  state.draftPath = state.currentPath
}

function formatFileSize(size?: number | null) {
  if (size === null || size === undefined) {
    return '--'
  }

  if (size < 1024) {
    return `${size} B`
  }

  if (size < 1024 * 1024) {
    return `${(size / 1024).toFixed(1)} KB`
  }

  if (size < 1024 * 1024 * 1024) {
    return `${(size / (1024 * 1024)).toFixed(1)} MB`
  }

  return `${(size / (1024 * 1024 * 1024)).toFixed(1)} GB`
}

function formatEntryType(entry: FileSystemEntry) {
  return entry.type === 'directory' ? '目录' : entry.extension || '文件'
}

function formatDateTime(value: string) {
  return new Date(value).toLocaleString()
}
</script>

<template>
  <div class="path-picker">
    <a-input v-model:value="state.draftPath" :placeholder="placeholder">
      <template #suffix>
        <a-button type="link" size="small" @click="openPicker">浏览</a-button>
      </template>
    </a-input>

    <a-modal
      v-model:open="state.open"
      :title="title"
      width="1180px"
      :style="{ top: '16px' }"
      :body-style="{ height: 'calc(100vh - 190px)', maxHeight: '680px', overflow: 'hidden', paddingBottom: '16px' }"
      wrap-class-name="path-picker-modal"
      @ok="handleConfirm"
    >
      <div class="path-picker__toolbar">
        <a-button @click="handleGoParent">上一级</a-button>

        <a-input v-model:value="state.draftPath" class="path-picker__path-input" />

        <a-button @click="handleValidateManualPath">校验</a-button>
      </div>

      <div class="path-picker__quick-actions">
        <a-button v-if="mode === 'directory'" size="small" @click="handleUseCurrentDirectory">
          选择当前目录
        </a-button>
        <a-button
          v-if="state.selectedPath"
          size="small"
          @click="toggleFavoritePath(state.selectedPath)"
        >
          {{ isSelectedPathFavorite ? '取消收藏' : '收藏当前路径' }}
        </a-button>
      </div>

      <a-spin :spinning="state.loading">
        <div class="path-picker__body">
          <aside class="path-picker__sidebar">
            <div class="path-picker__saved-card">
              <div class="path-picker__saved-title">可用盘符</div>
              <div class="path-picker__saved-list">
                <button
                  v-for="drive in state.drives"
                  :key="drive.path"
                  type="button"
                  class="path-picker__saved-item"
                  @click="handleNavigateToPath(drive.path)"
                >
                  <strong>{{ drive.name }}</strong>
                  <span>{{ drive.label || drive.type }}</span>
                </button>
              </div>
            </div>

            <div class="path-picker__saved-card">
              <div class="path-picker__saved-title">快捷入口</div>
              <a-empty v-if="state.shortcuts.length === 0" description="暂无快捷入口" :image="false" />
              <div v-else class="path-picker__saved-list">
                <button
                  v-for="shortcut in state.shortcuts"
                  :key="shortcut.path"
                  type="button"
                  class="path-picker__saved-item"
                  @click="handleNavigateToPath(shortcut.path)"
                >
                  <strong>{{ shortcut.label }}</strong>
                  <span>{{ shortcut.path }}</span>
                </button>
              </div>
            </div>

            <div class="path-picker__saved-card">
              <div class="path-picker__saved-title">最近使用</div>
              <a-empty v-if="state.recentPaths.length === 0" description="暂无记录" :image="false" />
              <div v-else class="path-picker__saved-list">
                <button
                  v-for="path in state.recentPaths"
                  :key="path"
                  type="button"
                  class="path-picker__saved-item"
                  @click="handleNavigateToPath(path)"
                >
                  <span>{{ path }}</span>
                </button>
              </div>
            </div>

            <div class="path-picker__saved-card">
              <div class="path-picker__saved-title">收藏目录</div>
              <a-empty v-if="state.favoritePaths.length === 0" description="暂无收藏" :image="false" />
              <div v-else class="path-picker__saved-list">
                <button
                  v-for="path in state.favoritePaths"
                  :key="path"
                  type="button"
                  class="path-picker__saved-item"
                  @click="handleNavigateToPath(path)"
                >
                  <span>{{ path }}</span>
                </button>
              </div>
            </div>
          </aside>

          <section class="path-picker__content">
            <div class="path-picker__current">
              <span>当前目录：</span>
              <a-breadcrumb>
                <a-breadcrumb-item v-for="item in breadcrumbItems" :key="item.path">
                  <a @click.prevent="handleNavigateToPath(item.path)">{{ item.label }}</a>
                </a-breadcrumb-item>
              </a-breadcrumb>
            </div>

            <div class="path-picker__filter-row">
              <a-input v-model:value="state.keyword" placeholder="按名称过滤当前目录项" allow-clear />
            </div>

            <div class="path-picker__list">
              <a-empty v-if="entries.length === 0" description="当前没有匹配项" />
              <div
                v-for="entry in entries"
                :key="entry.path"
                class="path-picker__item"
                :class="{ 'is-selected': state.selectedPath === entry.path }"
                @click="handleSelectEntry(entry)"
                @dblclick="handleOpenEntry(entry)"
              >
                <div class="path-picker__item-main">
                  <div class="path-picker__item-icon" :class="`is-${entry.type}`">
                    {{ entry.type === 'directory' ? 'DIR' : 'FILE' }}
                  </div>

                  <div class="path-picker__item-copy">
                    <strong>{{ entry.name }}</strong>
                    <p>{{ entry.path }}</p>
                  </div>
                </div>

                <div class="path-picker__item-meta">
                  <span>{{ formatEntryType(entry) }}</span>
                  <span>{{ entry.type === 'directory' ? '--' : formatFileSize(entry.size) }}</span>
                  <span>{{ formatDateTime(entry.modifiedAt) }}</span>
                </div>
              </div>
            </div>
          </section>
        </div>
      </a-spin>
    </a-modal>
  </div>
</template>

<style scoped>
.path-picker {
  width: 100%;
}

.path-picker__toolbar {
  display: flex;
  gap: 12px;
  margin-bottom: 16px;
}

.path-picker__quick-actions {
  display: flex;
  gap: 10px;
  margin-bottom: 14px;
}

.path-picker__path-input {
  flex: 1;
}

.path-picker__current {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 12px;
  color: #475569;
}

.path-picker__body {
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr);
  gap: 16px;
  height: calc(100vh - 300px);
  max-height: 570px;
  min-height: 0;
}

.path-picker__sidebar {
  display: flex;
  flex-direction: column;
  gap: 14px;
  min-height: 0;
  overflow: auto;
  padding-right: 4px;
}

.path-picker__saved-card {
  border: 1px solid rgba(15, 23, 42, 0.08);
  border-radius: 14px;
  padding: 14px;
  background: #fafcff;
}

.path-picker__content {
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
}

.path-picker__saved-title {
  margin-bottom: 10px;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
}

.path-picker__saved-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.path-picker__saved-item {
  text-align: left;
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: 8px 10px;
  border: 1px solid rgba(15, 23, 42, 0.08);
  border-radius: 10px;
  background: #fff;
  color: #334155;
  cursor: pointer;
}

.path-picker__saved-item:hover {
  border-color: rgba(22, 119, 255, 0.4);
  color: #1677ff;
}

.path-picker__saved-item span {
  color: #64748b;
  font-size: 12px;
  word-break: break-all;
}

.path-picker__saved-item strong {
  color: #0f172a;
}

.path-picker__filter-row {
  margin-bottom: 14px;
}

.path-picker__list {
  display: flex;
  flex-direction: column;
  gap: 10px;
  flex: 1;
  min-height: 0;
  overflow: auto;
}

.path-picker__item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 16px;
  padding: 14px 16px;
  border: 1px solid rgba(15, 23, 42, 0.08);
  border-radius: 14px;
  cursor: pointer;
  background: #fff;
  transition:
    border-color 0.16s ease,
    background-color 0.16s ease,
    box-shadow 0.16s ease,
    transform 0.16s ease;
}

.path-picker__item:hover {
  border-color: rgba(22, 119, 255, 0.28);
  box-shadow: 0 10px 24px rgba(15, 23, 42, 0.05);
  transform: translateY(-1px);
}

.path-picker__item-main {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
}

.path-picker__item-icon {
  width: 44px;
  height: 44px;
  border-radius: 14px;
  display: grid;
  place-items: center;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
  flex-shrink: 0;
}

.path-picker__item-icon.is-directory {
  background: rgba(22, 119, 255, 0.12);
  color: #1677ff;
}

.path-picker__item-icon.is-file {
  background: rgba(15, 23, 42, 0.08);
  color: #334155;
}

.path-picker__item-copy {
  min-width: 0;
}

.path-picker__item-copy strong {
  display: block;
  color: #0f172a;
}

.path-picker__item-copy p {
  margin: 6px 0 0;
  color: #64748b;
  font-size: 12px;
  word-break: break-all;
}

.path-picker__item-meta {
  display: grid;
  grid-template-columns: 90px 90px 160px;
  gap: 12px;
  align-items: center;
  flex-shrink: 0;
}

.path-picker__item-meta span {
  color: #64748b;
  font-size: 12px;
  white-space: nowrap;
  text-align: right;
}

.path-picker__item.is-selected {
  border-color: #1677ff;
  background: rgba(22, 119, 255, 0.06);
  box-shadow: inset 0 0 0 1px rgba(22, 119, 255, 0.12);
}

@media (max-width: 900px) {
  .path-picker__toolbar {
    flex-direction: column;
  }

  .path-picker__body {
    grid-template-columns: 1fr;
  }

  .path-picker__item {
    align-items: flex-start;
    flex-direction: column;
  }

  .path-picker__item-meta {
    grid-template-columns: 1fr;
    width: 100%;
  }

  .path-picker__item-meta span {
    text-align: left;
  }
}
</style>
