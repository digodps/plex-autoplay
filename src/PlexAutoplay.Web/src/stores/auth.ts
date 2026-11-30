import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { useApi, api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'

interface User {
  id: string
  email?: string
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(null)
  const user = ref<User | null>(null)
  const isSetupComplete = ref(false)
  const hasValidSession = ref(false)
  const loading = ref(false)
  const error = ref<string | null>(null)
  const redirectPath = ref<string | null>(null)

  const isAuthenticated = computed(() => !!token.value || hasValidSession.value)
  const userId = computed(() => user.value?.id ?? null)

  function setToken(newToken: string | null) {
    token.value = newToken
  }

  function setUser(newUser: User | null) {
    user.value = newUser
  }

  function setSetupComplete(complete: boolean) {
    isSetupComplete.value = complete
  }

  function setHasValidSession(valid: boolean) {
    hasValidSession.value = valid
  }

  async function checkAuth() {
    console.log('[checkAuth] called, hasValidSession:', hasValidSession.value, 'token:', token.value ? 'present' : 'null')
    try {
      const response = await api.auth.me()
      console.log('[checkAuth] api.auth.me response:', response.status, response.ok)
      if (response.ok) {
        const data = await response.json()
        user.value = { id: data.userId }
        isSetupComplete.value = data.isConfigured
        hasValidSession.value = true
        return true
      }
    } catch (e) {
      console.log('[checkAuth] error:', e)
      // Not authenticated
    }
    // Clear token on auth failure
    token.value = null
    user.value = null
    isSetupComplete.value = false
    hasValidSession.value = false
    return false
  }

  async function login(password: string) {
    loading.value = true
    error.value = null
    try {
      const response = await api.auth.login(password)
      if (!response.ok) {
        let msg = 'Credenciais inválidas'
        try {
          const err = await response.json()
          msg = err.message || msg
        } catch {
          // empty body on 401
        }
        throw new Error(msg)
      }
      const data = await response.json()
      setToken(data.token)
      user.value = { id: 'admin' } // Single admin user
      isSetupComplete.value = true
      hasValidSession.value = true
      return true
    } catch (e: unknown) {
      error.value = e instanceof Error ? e.message : 'Login failed'
      return false
    } finally {
      loading.value = false
    }
  }

  async function setupPassword(password: string) {
    loading.value = true
    error.value = null
    const { t } = useI18n()
    try {
      const response = await api.auth.setupPassword(password)
      if (!response.ok) {
        let msg = t('auth.setupFailed')
        try {
          const err = await response.json()
          const errorCode = err.errors?.[0] || err.message
          if (errorCode) {
            msg = t(`auth.${errorCode}`)
          }
        } catch {
          // empty body
        }
        throw new Error(msg)
      }
      const result = await response.json()
      if (result?.token) {
        setToken(result.token)
        user.value = { id: 'admin' }
        hasValidSession.value = true
      }
      isSetupComplete.value = true
      return true
    } catch (e: unknown) {
      error.value = e instanceof Error ? e.message : 'Setup failed'
      return false
    } finally {
      loading.value = false
    }
  }

  async function setup(data: {
    newPassword: string
    plexUrl: string
    plexToken: string
    mediaRoots: string[]
  }) {
    loading.value = true
    error.value = null
    try {
      const response = await api.auth.setup(data)
      if (!response.ok) {
        const err = await response.json()
        throw new Error(err.errors?.[0] || 'Setup failed')
      }
      const result = await response.json()
      if (result?.token) {
        setToken(result.token)
        user.value = { id: 'admin' }
        hasValidSession.value = true
      }
      isSetupComplete.value = true
      return true
    } catch (e: unknown) {
      error.value = e instanceof Error ? e.message : 'Setup failed'
      return false
    } finally {
      loading.value = false
    }
  }

  async function changePassword(currentPassword: string, newPassword: string) {
    loading.value = true
    error.value = null
    const { t } = useI18n()
    try {
      const response = await api.auth.changePassword(currentPassword, newPassword)
      if (!response.ok) {
        const err = await response.json()
        const errorCodes = err.errors || []
        let msg = errorCodes.length > 0 ? t(`auth.${errorCodes[0]}`) : t('auth.changePasswordFailed')
        throw new Error(msg)
      }
      return true
    } catch (e: unknown) {
      error.value = e instanceof Error ? e.message : t('auth.changePasswordFailed')
      return false
    } finally {
      loading.value = false
    }
  }

  async function checkSetupStatus() {
    try {
      const response = await api.auth.setupStatus()
      if (response.ok) {
        const data = await response.json()
        isSetupComplete.value = !data.setupRequired
        return data.setupRequired
      }
    } catch {
      // Ignore
    }
    return false
  }

  async function logout() {
    try {
      await api.auth.logout()
    } catch {
      // Ignore errors, still clear local state
    }
    token.value = null
    user.value = null
    isSetupComplete.value = false
    hasValidSession.value = false
  }

  function setRedirectPath(path: string) {
    redirectPath.value = path
  }

  function consumeRedirectPath(): string | null {
    const path = redirectPath.value
    redirectPath.value = null
    return path
  }

  return {
    token,
    user,
    isSetupComplete,
    hasValidSession,
    loading,
    error,
    isAuthenticated,
    userId,
    setToken,
    setUser,
    setSetupComplete,
    setHasValidSession,
    checkAuth,
    login,
    setupPassword,
    setup,
    changePassword,
    checkSetupStatus,
    logout,
    setRedirectPath,
    consumeRedirectPath,
  }
})