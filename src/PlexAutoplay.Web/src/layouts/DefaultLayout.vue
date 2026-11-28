<script setup lang="ts">
import Navbar from '@/components/Navbar.vue'
import SetupModal from '@/components/SetupModal.vue'
import Icon from '@/components/Icon.vue'
import Modal from '@/components/Modal.vue'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { useConfirm } from '@/composables/useConfirm'

const authStore = useAuthStore()
const { toasts, removeToast } = useToast()
const { isOpen: confirmOpen, options: confirmOptions, close: confirmClose } = useConfirm()
</script>

<template>
  <div class="layout">
    <Navbar />

    <main class="layout-main">
      <router-view />
    </main>

    <!-- Toast container -->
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

    <!-- Confirm modal -->
    <Modal
      v-model="confirmOpen"
      :title="confirmOptions?.title"
      size="sm"
    >
      <p class="text-text-secondary">{{ confirmOptions?.message }}</p>
      <template #footer>
        <button class="btn btn-secondary" @click="confirmClose(false)">
          {{ confirmOptions?.cancelText || 'Cancelar' }}
        </button>
        <button
          class="btn"
          :class="confirmOptions?.variant === 'danger' ? 'btn-danger' : 'btn-primary'"
          @click="confirmClose(true)"
        >
          {{ confirmOptions?.confirmText || 'Confirmar' }}
        </button>
      </template>
    </Modal>

    <!-- Setup modal -->
    <SetupModal v-model="authStore.showSetupModal" />
  </div>
</template>