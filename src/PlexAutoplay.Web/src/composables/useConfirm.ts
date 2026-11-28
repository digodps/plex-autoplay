import { ref } from 'vue'

export interface ConfirmOptions {
  title: string
  message: string
  confirmText?: string
  cancelText?: string
  variant?: 'danger' | 'primary'
}

export function useConfirm() {
  const isOpen = ref(false)
  const options = ref<ConfirmOptions | null>(null)
  let resolveRef: ((value: boolean) => void) | null = null

  const confirm = (opts: ConfirmOptions): Promise<boolean> => {
    return new Promise((resolve) => {
      options.value = {
        confirmText: opts.confirmText || 'Confirmar',
        cancelText: opts.cancelText || 'Cancelar',
        variant: opts.variant || 'primary',
        ...opts,
      }
      isOpen.value = true
      resolveRef = resolve
    })
  }

  const close = (result: boolean) => {
    isOpen.value = false
    if (resolveRef) {
      resolveRef(result)
      resolveRef = null
    }
    options.value = null
  }

  return {
    isOpen: ref(isOpen),
    options: ref(options),
    confirm,
    close,
  }
}