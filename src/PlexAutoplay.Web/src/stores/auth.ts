import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { useApi, api } from '@/composables/useApi'
import { i18n } from '@/i18n'

interface User {
  id: string
  email?: string
}

let _authCheckPromise: Promise<boolean> | null = null
let _lastAuthCheckTime = 0
const AUTH_CHECK_CACHE_MS = 2000
let _setupCheckPromise: Promise<boolean> | null = null
let _lastSetupCheckTime = 0
const SETUP_CHECK_CACHE_MS = 5000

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
    // Cache: skip if called too recently (router guard calls it on every navigation)
    const now = Date.now()
    if (now - _lastAuthCheckTime < AUTH_CHECK_CACHE_MS) {
      if (token.value) return true
      if (hasValidSession.value) return true
      return false
    }
    _lastAuthCheckTime = now

    // Debounce: if a check is already in progress, return the same promise
    if (_authCheckPromise) {
      return _authCheckPromise
    }
    _authCheckPromise = (async () => {
    try {
      const response = await api.auth.me()
      if (response.ok) {
        let responseText = ''
        try {
          responseText = await response.clone().text()
        } catch {
          // ignore
        }
        let data: unknown
        try {
          data = JSON.parse(responseText)
        } catch (e) {
          console.error('[checkAuth] Failed to parse response:', responseText, e)
          throw e
        }
        if (data && typeof data === 'object' && 'userId' in data) {
          user.value = { id: String(data.userId) }
          isSetupComplete.value = Boolean('isConfigured' in data ? data.isConfigured : true)
          hasValidSession.value = true
          return true
        }
      }
    } catch {
      // Not authenticated
    }
    // Clear token on auth failure
    token.value = null
    user.value = null
    isSetupComplete.value = false
    hasValidSession.value = false
    return false
  })()
    .finally(() => {
      _authCheckPromise = null
    })
    return _authCheckPromise
  }

  async function login(password: string) {
    loading.value = true
    error.value = null
    try {
      const response = await api.auth.login(password)
      let responseText = ''
      try {
        responseText = await response.clone().text()
      } catch {
        // ignore
      }
      if (!response.ok) {
        let msg = i18n.global.t('auth.invalidCredentials')
        try {
          const err = JSON.parse(responseText)
          if (err.message) {
            msg = i18n.global.t(`auth.${err.message}`)
          }
        } catch {
          // empty body on 401 or non-JSON
          console.error('[login] Non-JSON error response:', response.status, responseText)
        }
        throw new Error(msg)
      }
      let data: unknown
      try {
        data = JSON.parse(responseText)
      } catch (e) {
        console.error('[login] Failed to parse success response:', responseText, e)
        throw new Error('Login failed')
      }
      if (data && typeof data === 'object' && 'token' in data && typeof data.token === 'string') {
        setToken(data.token)
        user.value = { id: 'admin' }
        isSetupComplete.value = true
        hasValidSession.value = true
        // Reset auth check cache so the next navigation does a fresh check
        _lastAuthCheckTime = 0
        return true
      }
      throw new Error('Login failed: invalid response format')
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
    const t = i18n.global.t
    try {
      const response = await api.auth.setupPassword(password)
      let responseText = ''
      try {
        responseText = await response.clone().text()
      } catch {
        // ignore
      }
      if (!response.ok) {
        let msg = t('auth.setupFailed')
        try {
          const err = JSON.parse(responseText)
          const errorCode = err.errors?.[0] || err.message
          if (errorCode) {
            msg = t(`auth.${errorCode}`)
          }
        } catch {
          // Non-JSON error response - log for debugging
          console.error('[setupPassword] Non-JSON error response:', response.status, responseText)
        }
        throw new Error(msg)
      }
      let result: unknown
      try {
        result = JSON.parse(responseText)
      } catch (e) {
        console.error('[setupPassword] Failed to parse success response:', responseText, e)
        throw new Error(t('auth.setupFailed'))
      }
      if (result && typeof result === 'object' && 'token' in result && typeof result.token === 'string') {
        setToken(result.token)
        user.value = { id: 'admin' }
        hasValidSession.value = true
      }
      isSetupComplete.value = true
      _lastAuthCheckTime = 0
      _lastSetupCheckTime = 0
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
    const t = i18n.global.t
    try {
      const response = await api.auth.setup(data)
      if (!response.ok) {
        let errBody = ''
        try {
          errBody = await response.clone().text()
        } catch {
          // ignore
        }
        let msg = t('auth.setupFailed')
        try {
          const err = JSON.parse(errBody)
          const errorCode = err.errors?.[0] || err.message
          if (errorCode) {
            msg = t(`auth.${errorCode}`)
          }
        } catch {
          console.error('[setup] Non-JSON error response:', response.status, errBody)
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
      _lastAuthCheckTime = 0
      _lastSetupCheckTime = 0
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
    const t = i18n.global.t
    try {
      const response = await api.auth.changePassword(currentPassword, newPassword)
      let responseText = ''
      try {
        responseText = await response.clone().text()
      } catch {
        // ignore
      }
      if (!response.ok) {
        let msg = t('auth.changePasswordFailed')
        try {
          const err = JSON.parse(responseText)
          const errorCodes = err.errors || []
          if (errorCodes.length > 0) {
            msg = t(`auth.${errorCodes[0]}`)
          } else if (err.message) {
            msg = t(`auth.${err.message}`)
          }
        } catch {
          console.error('[changePassword] Non-JSON error response:', response.status, responseText)
        }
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
    // Cache: skip if called too recently (router guard calls it on every navigation)
    const now = Date.now()
    if (now - _lastSetupCheckTime < SETUP_CHECK_CACHE_MS) {
      return !isSetupComplete.value
    }
    _lastSetupCheckTime = now

    if (_setupCheckPromise) {
      return _setupCheckPromise
    }
    _setupCheckPromise = (async () => {
    try {
      const response = await api.auth.setupStatus()
      if (response.ok) {
        let responseText = ''
        try {
          responseText = await response.clone().text()
        } catch {
          // ignore
        }
        let data: unknown
        try {
          data = JSON.parse(responseText)
        } catch (e) {
          console.error('[checkSetupStatus] Failed to parse response:', responseText, e)
          return false
        }
        if (data && typeof data === 'object' && 'setupRequired' in data) {
          isSetupComplete.value = !Boolean(data.setupRequired)
          return Boolean(data.setupRequired)
        }
      }
    } catch (e) {
      console.error('[checkSetupStatus] Error:', e)
    }
    return false
  })().finally(() => {
    _setupCheckPromise = null
  })
    return _setupCheckPromise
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