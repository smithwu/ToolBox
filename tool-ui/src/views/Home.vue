<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { message } from 'antdv-next'
import { useRouter } from 'vue-router'
import { login } from '@/api/auth'
import { setToken } from '@/utils/auth'

const formState = reactive({
  password: '',
})

const router = useRouter()
const submitting = ref(false)

const featureItems = ['总览清晰', '工具集中', '任务可追踪']

const canSubmit = computed(() => formState.password.trim())

const handleLogin = async () => {
  if (!canSubmit.value) {
    message.warning('请输入登录密码')
    return
  }

  submitting.value = true

  try {
    const response = await login(formState.password)
    setToken(response.data.data.token)
    message.success('登录成功')
    await router.push('/overview')
  } catch (error) {
    console.error(error)
    message.error('登录失败，请检查密码')
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="login-page">
    <div class="login-shell">
      <section class="login-hero">
        <div class="brand-mark">
          <div class="brand-mark__icon">工具</div>
          <div>
            <p class="brand-mark__name">工具箱</p>
            <p class="brand-mark__meta">统一管理常用工具与任务操作</p>
          </div>
        </div>

        <div class="hero-copy">
          <a-tag color="blue" bordered="false" class="hero-copy__tag">密码登录</a-tag>
          <h1>简洁登录，快速进入工具箱</h1>
          <p>输入登录密码后，即可查看总览、进入工具中心并继续具体操作。</p>
        </div>

        <div class="hero-panel" aria-hidden="true">
          <div class="hero-panel__bar"></div>
          <div class="hero-panel__line"></div>
          <div class="hero-panel__chips">
            <span v-for="item in featureItems" :key="item">{{ item }}</span>
          </div>
        </div>
      </section>

      <section class="login-panel">
        <a-card :bordered="false" class="login-card">
          <div class="login-card__title">
            <span>密码登录</span>
            <a-tag bordered="false">工具箱</a-tag>
          </div>

          <div class="login-card__intro">
            <h2>欢迎回来</h2>
            <p>输入服务端配置密码，继续使用文件工具、任务工具与系统设置。</p>
          </div>

          <a-form layout="vertical" :model="formState" class="login-form" @finish="handleLogin">
            <a-form-item label="登录密码">
              <a-input-password
                v-model:value="formState.password"
                size="large"
                placeholder="请输入服务端配置密码"
              >
                <template #prefix>
                  <span class="input-prefix">密</span>
                </template>
              </a-input-password>
            </a-form-item>

            <div class="login-form__hint">当前版本采用单密码登录方式。</div>

            <a-button
              type="primary"
              size="large"
              block
              :disabled="!canSubmit"
              :loading="submitting"
              @click="handleLogin"
            >
              登录工具箱
            </a-button>
          </a-form>
        </a-card>
      </section>
    </div>
  </div>
</template>

<style scoped>
.login-page {
  min-height: 100vh;
  padding: 32px;
  background:
    radial-gradient(circle at top left, rgba(22, 119, 255, 0.08), transparent 26%),
    linear-gradient(180deg, #f7f9fc 0%, #f3f6fa 100%);
}

.login-shell {
  min-height: calc(100vh - 64px);
  max-width: 1280px;
  margin: 0 auto;
  display: grid;
  grid-template-columns: minmax(520px, 1fr) 420px;
  gap: 40px;
  align-items: center;
}

.login-hero {
  max-width: 620px;
  padding-left: 12px;
}

.brand-mark {
  display: flex;
  align-items: center;
  gap: 14px;
}

.brand-mark__icon {
  width: 48px;
  height: 48px;
  border-radius: 16px;
  display: grid;
  place-items: center;
  background: linear-gradient(135deg, #1677ff, #4096ff);
  color: #fff;
  font-size: 17px;
  font-weight: 700;
  letter-spacing: 0.08em;
  box-shadow: 0 10px 20px rgba(22, 119, 255, 0.18);
}

.brand-mark__name {
  margin: 0;
  color: #0f172a;
  font-size: 22px;
  font-weight: 700;
}

.brand-mark__meta {
  margin: 4px 0 0;
  color: #64748b;
  font-size: 14px;
}

.hero-copy {
  margin-top: 40px;
}

.hero-copy__tag {
  margin-bottom: 18px;
  padding-inline: 12px;
  height: 30px;
  line-height: 30px;
  border-radius: 999px;
  background: rgba(22, 119, 255, 0.08);
  color: #1677ff;
}

.hero-copy h1 {
  margin: 0;
  color: #0f172a;
  font-size: 44px;
  line-height: 1.18;
  font-weight: 700;
  letter-spacing: -0.02em;
}

.hero-copy p {
  max-width: 560px;
  margin: 18px 0 0;
  color: #64748b;
  font-size: 16px;
  line-height: 1.85;
}

.hero-panel {
  margin-top: 36px;
  padding: 24px;
  border-radius: 24px;
  border: 1px solid rgba(15, 23, 42, 0.06);
  background: rgba(255, 255, 255, 0.72);
}

.hero-panel__bar {
  width: 160px;
  height: 10px;
  border-radius: 999px;
  background: linear-gradient(90deg, #1677ff, rgba(22, 119, 255, 0.18));
}

.hero-panel__line {
  margin-top: 18px;
  height: 72px;
  border-radius: 16px;
  background:
    linear-gradient(rgba(148, 163, 184, 0.16) 1px, transparent 1px),
    linear-gradient(90deg, rgba(148, 163, 184, 0.16) 1px, transparent 1px);
  background-size: 24px 24px;
  background-color: #f8fafc;
}

.hero-panel__chips {
  display: flex;
  gap: 12px;
  margin-top: 18px;
  flex-wrap: wrap;
}

.hero-panel__chips span {
  padding: 8px 12px;
  border-radius: 999px;
  background: rgba(15, 23, 42, 0.05);
  color: #334155;
  font-size: 13px;
}

.login-panel {
  display: flex;
  justify-content: center;
}

:deep(.login-card) {
  width: 100%;
  border-radius: 28px;
  border: 1px solid rgba(15, 23, 42, 0.06);
  background: rgba(255, 255, 255, 0.92);
  box-shadow: 0 18px 48px rgba(15, 23, 42, 0.08);
}

:deep(.login-card .ant-card-body) {
  padding: 32px;
}

.login-card__title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  color: #0f172a;
  font-size: 15px;
  font-weight: 600;
}

.login-card__intro {
  margin-top: 28px;
}

.login-card__intro h2 {
  margin: 0;
  color: #0f172a;
  font-size: 30px;
  line-height: 1.24;
  font-weight: 700;
}

.login-card__intro p {
  margin: 12px 0 0;
  color: #64748b;
  font-size: 14px;
  line-height: 1.8;
}

.login-form {
  margin-top: 28px;
}

:deep(.login-form .ant-form-item) {
  margin-bottom: 18px;
}

:deep(.login-form .ant-form-item-label > label) {
  color: #334155;
  font-size: 14px;
  font-weight: 500;
}

:deep(.login-form .ant-input-affix-wrapper),
:deep(.login-form .ant-input-password) {
  border-radius: 14px;
  padding-block: 11px;
  border-color: rgba(148, 163, 184, 0.34);
  background: #f8fafc;
  box-shadow: none;
}

:deep(.login-form .ant-input-affix-wrapper:hover),
:deep(.login-form .ant-input-password:hover) {
  border-color: rgba(22, 119, 255, 0.5);
}

:deep(.login-form .ant-input-affix-wrapper-focused),
:deep(.login-form .ant-input-password-focused) {
  border-color: #1677ff;
  box-shadow: 0 0 0 4px rgba(22, 119, 255, 0.1);
}

:deep(.login-form .ant-input-prefix) {
  margin-inline-end: 10px;
}

.input-prefix {
  display: inline-grid;
  place-items: center;
  width: 18px;
  height: 18px;
  border-radius: 6px;
  background: rgba(22, 119, 255, 0.1);
  color: #1677ff;
  font-size: 11px;
  font-weight: 700;
  line-height: 1;
}

.login-form__hint {
  margin-bottom: 20px;
  color: #64748b;
  font-size: 13px;
}

:deep(.login-form .ant-btn) {
  height: 48px;
  border-radius: 14px;
  font-size: 16px;
  font-weight: 600;
  box-shadow: 0 10px 20px rgba(22, 119, 255, 0.18);
}
</style>
