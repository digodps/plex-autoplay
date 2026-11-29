<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { useToast } from '@/composables/useToast'
import Icon from '@/components/Icon.vue'
import PasswordInput from '@/components/PasswordInput.vue'

const router = useRouter()
const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()
const { toasts, removeToast } = useToast()

const form = ref({
  newPassword: '',
  confirmPassword: '',
})

const loading = ref(false)
const error = ref('')

async function handleSubmit() {
  if (form.value.newPassword !== form.value.confirmPassword) {
    toast.error(t('auth.passwordMismatch'))
    return
  }

  if (form.value.newPassword.length < 8) {
    toast.error(t('auth.passwordTooShort', { min: 8 }))
    return
  }

  if (form.value.newPassword.length > 128) {
    toast.error(t('auth.passwordTooLong', { max: 128 }))
    return
  }

  loading.value = true
  error.value = ''

  const success = await authStore.setupPassword(form.value.newPassword)

  if (success) {
    toast.success(t('auth.setupPasswordSuccess'))
    // Redirect to settings to finish configuration (Plex tab)
    await router.push('/settings?tab=plex')
  } else {
    error.value = authStore.error || t('auth.setupFailed')
  }

  loading.value = false
}
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-bg-primary px-4 py-12">
    <div class="w-full max-w-md">
      <div class="text-center mb-8">
        <div class="p-3 rounded-lg bg-text-primary/10 text-text-primary mx-auto mb-4 w-fit">
          <Icon name="PlayCircle" :size="48" />
        </div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('app.name') }}</h1>
        <p class="text-text-secondary mt-1">{{ t('auth.setupPasswordDescription') }}</p>
      </div>

      <div class="card p-6 space-y-6">
        <h2 class="text-xl font-semibold text-text-primary">{{ t('auth.setupPasswordTitle') }}</h2>

        <div v-if="error" class="p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm">
          {{ error }}
        </div>

        <form @submit.prevent="handleSubmit" class="space-y-4" data-testid="setup-form">
          <div class="space-y-4">
            <h3 class="text-lg font-medium text-text-primary">{{ t('auth.newPassword') }}</h3>
            <div class="grid gap-4 sm:grid-cols-2">
              <div>
                <label class="block text-sm font-medium text-text-secondary mb-1.5">
                  {{ t('auth.newPassword') }}
                </label>
                <PasswordInput
                  v-model="form.newPassword"
                  class="input"
                  autocomplete="new-password"
                  :placeholder="t('auth.passwordPlaceholder')"
                  data-testid="password-input"
                />
              </div>
            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">
                {{ t('auth.confirmPassword') }}
              </label>
              <PasswordInput
                v-model="form.confirmPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('auth.confirmPassword')"
                data-testid="confirm-password-input"
              />
            </div>
          </div>
        </div>

        </form>

        <button
          type="button"
          class="btn btn-primary w-full py-2.5 text-lg"
          @click="handleSubmit"
          :disabled="loading"
          data-testid="submit-btn"
        >
          <span v-if="loading" class="flex items-center justify-center gap-2">
            <span class="loading-spinner" />
            {{ t('common.loading') }}
          </span>
          <span v-else>{{ t('auth.submit') }}</span>
        </button>
      </div>
    </div>

    <!-- Toast container (SetupView is outside DefaultLayout) -->
    <div class="toast-container" v-if="toasts.length">
      <div
        v-for="toast in toasts"
        :key="toast.id"
        :class="['toast', `toast-${toast.type}`]"
        @click="removeToast(toast.id)"
      >
        <div class="flex-1 min-w-0">
          <p class="font-medium text-text-primary">{{ toast.title }}</p>
          <p v-if="toast.message" class="text-sm text-text-secondary mt-0.5">{{ toast.message }}</p>
        </div>
        <Icon name="X" :size="18" class="text-text-muted flex-shrink-0" />
      </div>
    </div>
  </div>
</template>