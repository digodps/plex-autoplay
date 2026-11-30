<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { useApi } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'
import PasswordInput from '@/components/PasswordInput.vue'
import { ElMessageBox, ElMessage } from 'element-plus'

const router = useRouter()
const authStore = useAuthStore()
const { t } = useI18n()

const password = ref('')
const loading = ref(false)
const error = ref('')
const showResetModal = ref(false)
const resetPassword = ref('')
const resetLoading = ref(false)

console.log('[LoginView] component loaded')
onMounted(async () => {
  console.log('[LoginView] onMounted')
  if (authStore.isAuthenticated) {
    await authStore.checkAuth()
    if (!authStore.isSetupComplete) {
      await router.push({ name: 'setup' })
    }
  }
})

async function handleSubmit() {
  console.log('[LoginView] handleSubmit called')
  if (!password.value.trim()) {
    error.value = t('auth.passwordTooShort', { min: 1 })
    return
  }

  loading.value = true
  error.value = ''

  try {
    const response = await useApi().post('/api/auth/login', { password: password.value })
    console.log('[LoginView] login response:', response.status, response.ok)
    if (!response.ok) {
      if (response.status === 409) {
        await router.push({ name: 'setup' })
        return
      }
      if (response.status === 401) {
        const err = await response.json()
        error.value = err.message || t('auth.invalidCredentials')
        return
      }
      error.value = t('auth.invalidCredentials')
      return
    }
    
    const data = await response.json()
    console.log('[LoginView] login successful, setting auth state')
    authStore.setToken(data.token)
    authStore.setUser({ id: 'admin' })
    authStore.setSetupComplete(true)
    authStore.setHasValidSession(true)
    console.log('[LoginView] hasValidSession set to:', authStore.hasValidSession)
    
    await new Promise(resolve => setTimeout(resolve, 500))
    
    const redirect = authStore.consumeRedirectPath()
    await router.push(redirect || '/')
  } catch (e) {
    console.log('[LoginView] login error:', e)
    error.value = t('auth.invalidCredentials')
  } finally {
    loading.value = false
  }
}

async function handleResetPassword() {
  if (!resetPassword.value.trim()) {
    ElMessage.error(t('auth.passwordTooShort', { min: 1 }))
    return
  }

  resetLoading.value = true
  try {
    const response = await useApi().post('/api/auth/setup/password', { password: resetPassword.value })
    if (!response.ok) {
      const err = await response.json()
      ElMessage.error(err.errors?.[0] || t('auth.resetFailed'))
      return
    }
    const data = await response.json()
    authStore.setToken(data.token)
    authStore.setUser({ id: 'admin' })
    authStore.setSetupComplete(true)
    authStore.setHasValidSession(true)
    showResetModal.value = false
    resetPassword.value = ''
    ElMessage.success(t('auth.resetSuccess'))
    
    await new Promise(resolve => setTimeout(resolve, 500))
    const redirect = authStore.consumeRedirectPath()
    await router.push(redirect || '/')
  } catch (e) {
    ElMessage.error(t('auth.resetFailed'))
  } finally {
    resetLoading.value = false
  }
}

function openResetModal() {
  showResetModal.value = true
  resetPassword.value = ''
}
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-bg-primary px-4">
    <div class="w-full max-w-md">
      <div class="text-center mb-8">
        <div class="p-3 rounded-lg bg-text-primary/10 text-text-primary mx-auto mb-4 w-fit">
          <Icon name="PlayCircle" :size="48" />
        </div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('app.name') }}</h1>
        <p class="text-text-secondary mt-1">{{ t('app.tagline') }}</p>
      </div>

      <div class="card p-6">
        <h2 class="text-xl font-semibold text-text-primary mb-6 text-center">{{ t('auth.login') }}</h2>

        <div v-if="error" class="mb-4 p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm" data-testid="login-error">
          {{ error }}
        </div>

        <form @submit.prevent="handleSubmit" class="space-y-4" data-testid="login-form">
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">
              {{ t('auth.password') }}
            </label>
            <PasswordInput
              v-model="password"
              :disabled="loading"
              @keypress.enter="handleSubmit"
              class="input"
              :placeholder="t('auth.passwordPlaceholder')"
              autocomplete="current-password"
              data-testid="password-input"
            />
          </div>

          <button
            type="submit"
            class="btn btn-primary w-full py-2.5"
            :disabled="loading"
            data-testid="submit-btn"
          >
            <span v-if="loading" class="flex items-center justify-center gap-2">
              <span class="loading-spinner" />
              {{ t('common.loading') }}
            </span>
            <span v-else>{{ t('auth.submit') }}</span>
          </button>
        </form>

        <div class="mt-4 text-center">
          <a href="#" @click.prevent="openResetModal" class="text-sm text-text-primary hover:underline" data-testid="forgot-password-link">
            {{ t('auth.forgotPassword') }}
          </a>
        </div>
      </div>
    </div>
  </div>

  <el-dialog v-model="showResetModal" :title="t('auth.resetPasswordTitle')" width="400px" :before-close="() => true" destroy-on-close>
    <div class="space-y-4">
      <p class="text-text-secondary text-sm">{{ t('auth.resetPasswordDescription') }}</p>
      <div>
        <label class="block text-sm font-medium text-text-secondary mb-1.5">
          {{ t('auth.newPassword') }}
        </label>
        <PasswordInput
          v-model="resetPassword"
          :disabled="resetLoading"
          @keypress.enter="handleResetPassword"
          class="input"
          :placeholder="t('auth.newPasswordPlaceholder')"
          autocomplete="new-password"
        />
      </div>
      <div class="flex gap-2 justify-end pt-2">
        <el-button @click="showResetModal = false" :loading="resetLoading">{{ t('common.cancel') }}</el-button>
        <el-button type="primary" @click="handleResetPassword" :loading="resetLoading">{{ t('auth.reset') }}</el-button>
      </div>
    </div>
  </el-dialog>
</template>