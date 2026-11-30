import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { useApi } from '@/composables/useApi'
import type { ApiNamespace } from '@/composables/useApi'

const api = {} as ApiNamespace

interface User {
  id: string
  email?: string
}

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(null)
  const user = ref<User | null>(null)
  const isSetupComplete = ref(false)
  const loading = ref(false)
  const error = ref<string | null>(null)
  const redirectPath = ref<string | null>(null)

  const isAuthenticated = computed(() => !!token.value)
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

  async function checkAuth() {
    try {
      const response = await api.auth.me()
      if (response.ok) {
        const data = await response.json()
        user.value = { id: data.userId }
        isSetupComplete.value = data.isConfigured
        return true
      }
    } catch {
      // Not authenticated
    }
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
    try {
      const response = await api.auth.setupPassword(password)
      if (!response.ok) {
        let msg = 'Setup failed'
        try {
          const err = await response.json()
          msg = err.errors?.[0] || err.message || msg
        } catch {
          // empty body
        }
        throw new Error(msg)
      }
      const result = await response.json()
      if (result?.token) {
        setToken(result.token)
        user.value = { id: 'admin' }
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
    try {
      const response = await api.auth.changePassword(currentPassword, newPassword)
      if (!response.ok) {
        const err = await response.json()
        throw new Error(err.message || 'Failed to change password')
      }
      return true
    } catch (e: unknown) {
      error.value = e instanceof Error ? e.message : 'Failed to change password'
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
    loading,
    error,
    isAuthenticated,
    userId,
    setToken,
    setUser,
    setSetupComplete,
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