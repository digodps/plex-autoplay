import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'

const API_BASE = import.meta.env.VITE_API_BASE_URL || ''

interface RequestOptions extends RequestInit {
  params?: Record<string, string | number | boolean | undefined>
}

function buildUrl(path: string, params?: Record<string, string | number | boolean | undefined>) {
  const url = new URL(path, API_BASE || window.location.origin)
  if (params) {
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined && value !== null) {
        url.searchParams.append(key, String(value))
      }
    })
  }
  return url.toString()
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<Response> {
  const authStore = useAuthStore()
  const toast = useToast()

  const headers: HeadersInit = {
    'Content-Type': 'application/json',
    ...options.headers,
  }

  if (authStore.token) {
    ;(headers as Record<string, string>)['Authorization'] = `Bearer ${authStore.token}`
  }

  const response = await fetch(buildUrl(path, options.params), {
    ...options,
    headers,
  })

  if (response.status === 401) {
    authStore.logout()
    toast.error('Sessão expirada. Faça login novamente.')
    // Redirect to login will be handled by router guard
    return response
  }

  return response
}

export function useApi() {
  return {
    get: <T>(path: string, params?: Record<string, string | number | boolean | undefined>) =>
      request<T>(path, { method: 'GET', params }),

    post: <T>(path: string, body: unknown, params?: Record<string, string | number | boolean | undefined>) =>
      request<T>(path, { method: 'POST', body: JSON.stringify(body), params }),

    put: <T>(path: string, body: unknown, params?: Record<string, string | number | boolean | undefined>) =>
      request<T>(path, { method: 'PUT', body: JSON.stringify(body), params }),

    patch: <T>(path: string, body: unknown, params?: Record<string, string | number | boolean | undefined>) =>
      request<T>(path, { method: 'PATCH', body: JSON.stringify(body), params }),

    delete: <T>(path: string, params?: Record<string, string | number | boolean | undefined>) =>
      request<T>(path, { method: 'DELETE', params }),
  }
}

// Type-safe API helpers
export const api = {
  auth: {
    login: (password: string) => useApi().post('/api/auth/login', { password }),
    setup: (data: { newPassword: string; plexUrl: string; plexToken: string; mediaRoots: string[] }) =>
      useApi().post('/api/auth/setup', data),
    changePassword: (currentPassword: string, newPassword: string) =>
      useApi().put('/api/auth/password', { currentPassword, newPassword }),
    me: () => useApi().get('/api/auth/me'),
    setupStatus: () => useApi().get('/api/auth/setup/status'),
  },

  plex: {
    libraries: () => useApi().get('/api/plex/libraries'),
    scanLibrary: (id: string) => useApi().post(`/api/plex/libraries/${id}/scan`, {}),
    syncStatus: (page = 1, pageSize = 100) => useApi().get('/api/plex/sync/status', { page, pageSize }),
    syncLogs: (params: { jobId?: string; from?: string; to?: string; level?: string; text?: string; page?: number; pageSize?: number }) =>
      useApi().get('/api/plex/sync/logs', params),
    identity: (plexUrl: string, plexToken: string) => useApi().post('/api/plex/identity', { plexUrl, plexToken }),
  },

  markers: {
    list: () => useApi().get('/api/markers'),
    get: (ratingKey: string) => useApi().get(`/api/markers/${ratingKey}`),
    create: (data: { ratingKey: string; kind: string; startMs: number; endMs: number }) =>
      useApi().post('/api/markers', data),
    update: (ratingKey: string, kind: string, data: { startMs: number; endMs: number }) =>
      useApi().put(`/api/markers/${ratingKey}/${kind}`, data),
    delete: (ratingKey: string, kind: string) => useApi().delete(`/api/markers/${ratingKey}/${kind}`),
  },

  series: {
    list: (params: { page?: number; pageSize?: number; query?: string }) => useApi().get('/api/series', params),
    episodes: (seriesKey: string) => useApi().get(`/api/series/${seriesKey}/episodes`),
    updateProgress: (ratingKey: string, watched: boolean, watchProgress: number) =>
      useApi().post(`/api/series/episodes/${ratingKey}/progress`, { watched, watchProgress }),
    autoPlay: {
      get: () => useApi().get('/api/user/preferences/autoplay'),
      set: (enabled: boolean) => useApi().put('/api/user/preferences/autoplay', { enabled }),
    },
  },

  sessions: {
    list: () => useApi().get('/api/sessions'),
  },

  settings: {
    get: () => useApi().get('/api/settings'),
    update: (data: { plexUrl?: string; plexToken?: string; mediaRoots?: string[]; syncIntervalMinutes?: number }) =>
      useApi().put('/api/settings', data),
  },

  theme: {
    get: () => useApi().get('/api/theme'),
    set: (data: { mode: 'light' | 'dark' | 'auto'; accentColor: string }) => useApi().put('/api/theme', data),
  },

  logs: {
    stream: () => useApi().get('/api/logs/stream'),
  },

  images: {
    proxy: (path: string) => `${API_BASE}/api/images/${path}`,
  },

  filesystem: {
    directories: (path?: string) => useApi().get('/api/filesystem/directories', { path }),
  },
}