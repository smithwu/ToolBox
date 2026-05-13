<script setup lang="ts">
import { onMounted, reactive } from 'vue'
import { message } from 'antdv-next'
import { getSettings, updatePassword } from '@/api/settings'

interface FileSystemAccessScope {
  operatingSystem: string
  allowedRoots: string[]
  blockedRoots: string[]
  policySummary: string
}

const state = reactive({
  loading: false,
  saving: false,
  accessScope: null as FileSystemAccessScope | null,
})

const passwordForm = reactive({
  oldPassword: '',
  newPassword: '',
})

async function loadSettings() {
  state.loading = true

  try {
    const response = await getSettings()
    state.accessScope = response.data.data.fileSystemAccess
  } catch (error) {
    console.error(error)
    message.error('加载设置失败')
  } finally {
    state.loading = false
  }
}

async function handleUpdatePassword() {
  if (!passwordForm.oldPassword.trim() || !passwordForm.newPassword.trim()) {
    message.warning('请填写完整的密码信息')
    return
  }

  state.saving = true

  try {
    await updatePassword({
      oldPassword: passwordForm.oldPassword,
      newPassword: passwordForm.newPassword,
    })

    passwordForm.oldPassword = ''
    passwordForm.newPassword = ''
    message.success('密码修改成功')
  } catch (error: any) {
    console.error(error)
    message.error(error?.response?.data?.message || '密码修改失败')
  } finally {
    state.saving = false
  }
}

onMounted(async () => {
  await loadSettings()
})
</script>

<template>
  <div class="settings-page">
    <div class="settings-shell">
      <div class="settings-header">
        <div>
          <p class="settings-eyebrow">工具箱 Settings</p>
          <h1>系统设置</h1>
          <p>查看当前文件系统访问规则，并管理登录密码。</p>
        </div>

        <a-button @click="loadSettings">刷新</a-button>
      </div>

      <div class="settings-grid">
        <a-card :bordered="false" class="settings-card">
          <template #title>文件系统访问范围</template>

          <a-spin :spinning="state.loading">
            <template v-if="state.accessScope">
              <a-alert :message="state.accessScope.policySummary" type="info" show-icon />

              <div class="scope-block">
                <span class="scope-label">操作系统</span>
                <strong>{{ state.accessScope.operatingSystem }}</strong>
              </div>

              <div class="scope-block">
                <span class="scope-label">允许访问</span>
                <div class="scope-tags">
                  <a-tag v-for="root in state.accessScope.allowedRoots" :key="root" color="success">
                    {{ root }}
                  </a-tag>
                </div>
              </div>

              <div class="scope-block">
                <span class="scope-label">禁止访问</span>
                <div class="scope-tags">
                  <a-tag v-for="root in state.accessScope.blockedRoots" :key="root" color="error">
                    {{ root }}
                  </a-tag>
                </div>
              </div>
            </template>
          </a-spin>
        </a-card>

        <a-card :bordered="false" class="settings-card">
          <template #title>修改登录密码</template>

          <a-form layout="vertical">
            <a-form-item label="原密码">
              <a-input-password v-model:value="passwordForm.oldPassword" placeholder="请输入原密码" />
            </a-form-item>

            <a-form-item label="新密码">
              <a-input-password v-model:value="passwordForm.newPassword" placeholder="请输入新密码" />
            </a-form-item>

            <a-button type="primary" :loading="state.saving" @click="handleUpdatePassword">
              保存密码
            </a-button>
          </a-form>
        </a-card>
      </div>
    </div>
  </div>
</template>

<style scoped>
.settings-page {
  padding: 32px;
}

.settings-shell {
  display: flex;
  flex-direction: column;
  gap: 24px;
}

.settings-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 24px;
}

.settings-eyebrow {
  margin: 0 0 8px;
  color: #1677ff;
  font-weight: 600;
}

.settings-header h1 {
  margin: 0;
  font-size: 32px;
  color: #0f172a;
}

.settings-header p:last-child {
  margin: 12px 0 0;
  color: #475569;
}

.settings-grid {
  display: grid;
  grid-template-columns: 1.2fr 0.8fr;
  gap: 24px;
}

.settings-card {
  border-radius: 24px;
  box-shadow: 0 18px 50px rgba(15, 23, 42, 0.08);
}

.scope-block {
  margin-top: 20px;
}

.scope-label {
  display: block;
  margin-bottom: 10px;
  color: #64748b;
  font-size: 13px;
}

.scope-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

@media (max-width: 960px) {
  .settings-page {
    padding: 20px;
  }

  .settings-header {
    flex-direction: column;
  }

  .settings-grid {
    grid-template-columns: 1fr;
  }
}
</style>
