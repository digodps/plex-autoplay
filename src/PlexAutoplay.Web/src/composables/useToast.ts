import { ref, computed } from 'vue'

export type ToastType = 'success' | 'error' | 'info' | 'warning'

export interface Toast {
  id: number
  type: ToastType
  title: string
  message?: string
  duration?: number
}

const toasts = ref<Toast[]>([])
let toastId = 0

export function useToast() {
  const addToast = (type: ToastType, title: string, message?: string, duration = 5000) => {
    const id = ++toastId
    const toast: Toast = { id, type, title, message, duration }
    toasts.value.push(toast)

    if (duration > 0) {
      setTimeout(() => {
        removeToast(id)
      }, duration)
    }

    return id
  }

  const removeToast = (id: number) => {
    const index = toasts.value.findIndex(t => t.id === id)
    if (index > -1) {
      toasts.value.splice(index, 1)
    }
  }

  const success = (title: string, message?: string, duration?: number) =>
    addToast('success', title, message, duration)

  const error = (title: string, message?: string, duration?: number) =>
    addToast('error', title, message, duration ?? 8000)

  const info = (title: string, message?: string, duration?: number) =>
    addToast('info', title, message, duration)

  const warning = (title: string, message?: string, duration?: number) =>
    addToast('warning', title, message, duration)

  const clear = () => {
    toasts.value = []
  }

  return {
    toasts: computed(() => toasts.value),
    addToast,
    removeToast,
    success,
    error,
    info,
    warning,
    clear,
  }
}