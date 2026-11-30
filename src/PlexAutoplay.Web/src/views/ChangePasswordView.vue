<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import PasswordInput from '@/components/PasswordInput.vue'

const router = useRouter()
const authStore = useAuthStore()
const toast = useToast()
const { toasts, removeToast } = useToast()
const { t } = useI18n()

const form = ref({
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
})

const loading = ref(false)

async function handleSubmit() {
  if (form.value.newPassword !== form.value.confirmPassword) {
    toast.error(t('auth.passwordMismatch'))
    return
  }

  if (form.value.newPassword.length < 8) {
    toast.error(t('auth.passwordTooShort', { min: 8 }))
    return
  }

  loading.value = true

  const success = await authStore.changePassword(form.value.currentPassword, form.value.newPassword)

  if (success) {
    toast.success(t('toast.passwordChanged'))
    // Allow toast to be visible before navigation
    await new Promise(resolve => setTimeout(resolve, 1000))
    await router.push('/')
  }

  loading.value = false
}

function goBack() {
  router.push('/')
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
      </div>

      <div class="card p-6 space-y-6">
        <div class="flex items-center gap-3 mb-1">
          <button class="btn btn-ghost p-2" @click="goBack" aria-label="Back">
            <Icon name="ArrowLeft" :size="20" />
          </button>
          <h2 class="text-xl font-semibold text-text-primary">{{ t('auth.newPassword') }}</h2>
        </div>
        <p class="text-sm text-text-secondary ml-11 mb-4">{{ t('auth.changePasswordDescription') }}</p>

        <form @submit.prevent="handleSubmit" class="space-y-4" data-testid="change-password-form">
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">
              {{ t('auth.currentPassword') }}
            </label>
            <PasswordInput
              v-model="form.currentPassword"
              class="input"
              autocomplete="current-password"
              :placeholder="t('auth.passwordPlaceholder')"
              data-testid="current-input"
            />
          </div>

          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">
              {{ t('auth.newPassword') }}
            </label>
            <PasswordInput
              v-model="form.newPassword"
              class="input"
              autocomplete="new-password"
              :placeholder="t('auth.passwordPlaceholder')"
              data-testid="new-input"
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
              data-testid="confirm-input"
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

  <!-- Toast container (ChangePasswordView is outside DefaultLayout) -->
  <div class="toast-container" v-if="toasts.length">
    <div
      v-for="toast in toasts"
      :key="toast.id"
      :class="['toast', `toast-${toast.type}`]"
      :data-testid="`toast-${toast.type}`"
      @click="removeToast(toast.id)"
    >
      <div class="flex-1 min-w-0">
        <p class="font-medium text-text-primary">{{ toast.title }}</p>
        <p v-if="toast.message" class="text-sm text-text-secondary mt-0.5">{{ toast.message }}</p>
      </div>
      <Icon name="X" :size="18" class="text-text-muted flex-shrink-0" />
    </div>
  </div>
</template>