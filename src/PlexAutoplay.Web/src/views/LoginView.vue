<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { useApi } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'
import PasswordInput from '@/components/PasswordInput.vue'

const router = useRouter()
const authStore = useAuthStore()
const { t } = useI18n()

const password = ref('')
const loading = ref(false)
const error = ref('')

onMounted(async () => {
  if (authStore.isAuthenticated) {
    await authStore.checkAuth()
    if (!authStore.isSetupComplete) {
      await router.push({ name: 'setup' })
    }
  }
})

async function handleSubmit() {
  if (!password.value.trim()) {
    error.value = t('auth.passwordTooShort', { min: 1 })
    return
  }

  loading.value = true
  error.value = ''

  try {
    const success = await authStore.login(password.value)
    if (!success) {
      error.value = authStore.error || t('auth.invalidCredentials')
      return
    }
    // On success, redirect
    await new Promise(resolve => setTimeout(resolve, 500))
    const redirect = authStore.consumeRedirectPath()
    await router.push(redirect || '/')
  } catch (e) {
    console.error('[LoginView] login error:', e)
    error.value = error.value || t('auth.invalidCredentials')
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="min-h-screen bg-bg-primary px-4 flex items-start justify-center pt-8 md:items-center md:pt-0">
    <div class="w-full max-w-md">
      <div class="text-center mb-8">
        <div class="p-3 rounded-lg bg-text-primary/10 text-text-primary mx-auto mb-3 md:mb-4 w-fit">
          <Icon name="PlayCircle" :size="48" />
        </div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('app.name') }}</h1>
        <p class="text-text-secondary mt-1">{{ t('app.tagline') }}</p>
      </div>

      <div class="card px-4 py-5 md:p-6">
        <h2 class="text-xl font-semibold text-text-primary mb-4 md:mb-6 text-center">{{ t('auth.login') }}</h2>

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
      </div>
    </div>
  </div>
</template>