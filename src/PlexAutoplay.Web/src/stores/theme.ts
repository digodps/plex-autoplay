import { defineStore } from 'pinia'
import { ref, computed, watch } from 'vue'
import { useApi } from '@/composables/useApi'

type ThemeMode = 'light' | 'dark' | 'auto'

interface ThemePreference {
  mode: ThemeMode
  accentColor: string
}

export const useThemeStore = defineStore('theme', () => {
  const mode = ref<ThemeMode>('auto')
  const accentColor = ref<string | null>(null)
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
    if (accentColor.value) {
      document.documentElement.style.setProperty('--color-accent', accentColor.value)
      localStorage.setItem('theme_accent', accentColor.value)
    } else {
      document.documentElement.style.removeProperty('--color-accent')
      localStorage.removeItem('theme_accent')
    }
  }

  function setMode(newMode: ThemeMode) {
    mode.value = newMode
    applyTheme()
    syncWithApi()
  }

  function setAccentColor(color: string | null) {
    accentColor.value = color
    if (color) {
      document.documentElement.style.setProperty('--color-accent', color)
      localStorage.setItem('theme_accent', color)
    } else {
      document.documentElement.style.removeProperty('--color-accent')
      localStorage.removeItem('theme_accent')
    }
    syncWithApi()
  }

  async function syncWithApi() {
    if (loading.value) return
    loading.value = true
    try {
      const payload: { mode: ThemeMode; accentColor?: string } = { mode: mode.value }
      if (accentColor.value) payload.accentColor = accentColor.value
      await api.put('/api/theme', payload)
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
        if (data.mode) mode.value = data.mode
        if (data.accentColor) {
          accentColor.value = data.accentColor
          document.documentElement.style.setProperty('--color-accent', data.accentColor)
        } else {
          accentColor.value = null
          document.documentElement.style.removeProperty('--color-accent')
        }
      }
    } catch {
      // Use localStorage defaults
    }
  }

  function init() {
    // Load from localStorage first (immediate)
    const storedMode = localStorage.getItem('theme_mode') as ThemeMode | null
    const storedAccent = localStorage.getItem('theme_accent')
    if (storedMode) mode.value = storedMode
    if (storedAccent) {
      accentColor.value = storedAccent
      document.documentElement.style.setProperty('--color-accent', storedAccent)
    } else {
      accentColor.value = null
    }
    applyTheme()

    // Listen for system theme changes
    const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)')
    mediaQuery.addEventListener('change', () => {
      if (mode.value === 'auto') {
        applyTheme()
      }
    })

    // Then sync with API
    loadFromApi()
  }

  watch(mode, applyTheme)

  return {
    mode,
    accentColor,
    loading,
    currentMode,
    isDark,
    setMode,
    setAccentColor,
    applyTheme,
    loadFromApi,
    init,
  }
})