import { defineStore } from 'pinia'
import { ref, computed, watch } from 'vue'
import { useApi } from '@/composables/useApi'

type ThemeMode = 'light' | 'dark' | 'auto'

export const useThemeStore = defineStore('theme', () => {
  const mode = ref<ThemeMode>('auto')
  const loading = ref(false)

  const api = useApi()

  const currentMode = computed(() => {
    if (mode.value === 'auto') {
      return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
    }
    return mode.value
  })

  const isDark = computed(() => currentMode.value === 'dark')

  function applyTheme() {
    document.documentElement.setAttribute('data-theme', currentMode.value)
    localStorage.setItem('theme_mode', mode.value)
  }

  function setMode(newMode: ThemeMode) {
    mode.value = newMode
    applyTheme()
    syncWithApi()
  }

  async function syncWithApi() {
    if (loading.value) return
    loading.value = true
    try {
      await api.put('/api/theme', {
        mode: mode.value === 'auto' ? 'system' : mode.value,
      })
    } catch {
      // Silently fail - local storage is source of truth
    } finally {
      loading.value = false
    }
  }

  async function loadFromApi() {
    try {
      const response = await api.get('/api/theme')
      if (response.ok) {
        const data = await response.json()
        if (data.mode) mode.value = data.mode === 'system' ? 'auto' : data.mode
      }
    } catch {
      // Use localStorage defaults
    }
  }

  function init() {
    // localStorage é a fonte da verdade (ver syncWithApi): se o modo já foi
    // escolhido localmente, não deixa um valor defasado do servidor (ex.:
    // PUT ainda em voo no momento do reload) sobrescrevê-lo.
    const storedMode = localStorage.getItem('theme_mode') as ThemeMode | null
    if (storedMode) mode.value = storedMode
    applyTheme()

    const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)')
    mediaQuery.addEventListener('change', () => {
      if (mode.value === 'auto') {
        applyTheme()
      }
    })

    if (!storedMode) loadFromApi()
  }

  watch(mode, applyTheme)

  return {
    mode,
    loading,
    currentMode,
    isDark,
    setMode,
    applyTheme,
    loadFromApi,
    init,
  }
})