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
  const { useAuthStore } = await import('@/stores/auth')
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
    setupPassword: (password: string) => useApi().post('/api/auth/setup/password', { password }),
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

  series: {
    list: (sectionKey: string, params?: { page?: number; pageSize?: number; query?: string }) =>
      useApi().get(`/api/series/${sectionKey}`, params),
    episodes: (sectionKey: string, seriesKey: string) =>
      useApi().get(`/api/series/${sectionKey}/${seriesKey}/episodes`),
  },

  sessions: {
    list: () => useApi().get('/api/sessions/skip-status'),
  },

  dashboard: {
    summary: () => useApi().get('/api/dashboard/summary'),
  },

  settings: {
    get: () => useApi().get('/api/settings'),
    update: (data: { plexUrl?: string; plexToken?: string; mediaRoots?: string[]; syncIntervalMinutes?: number }) =>
      useApi().put('/api/settings', {
        plex_url: data.plexUrl,
        plex_token: data.plexToken,
        media_roots: data.mediaRoots,
        sync_interval_minutes: data.syncIntervalMinutes,
      }),
  },

  theme: {
    get: () => useApi().get('/api/theme'),
    set: (data: { mode: 'light' | 'dark' | 'auto' }) =>
      useApi().put('/api/theme', {
        mode: data.mode === 'auto' ? 'system' : data.mode,
      }),
  },

  logs: {
    list: (params: { jobId?: string; from?: string; to?: string; level?: string; text?: string; page?: number; pageSize?: number }) =>
      useApi().get('/api/logs', params),
    stream: () => useApi().get('/api/logs/stream'),
  },

  images: {
    proxy: (path: string) => `${API_BASE}/api/images/${path}`,
  },

  filesystem: {
    directories: (path?: string) => useApi().get('/api/filesystem/directories', { path }),
  },

  markers: {
    sync: () => useApi().post('/api/markers/sync', {}),
    get: (ratingKey: string) => useApi().get(`/api/markers/${ratingKey}`),
    create: (data: { RatingKey: string; Kind: string; StartMs: number; EndMs: number }) =>
      useApi().post('/api/markers', data),
    update: (ratingKey: string, kind: string, data: { StartMs: number; EndMs: number }) =>
      useApi().put(`/api/markers/${ratingKey}/${kind}`, data),
    delete: (ratingKey: string, kind: string) => useApi().delete(`/api/markers/${kind}/${ratingKey}`),
    reprocessSeries: (seriesKey: string) => useApi().post(`/api/markers/reprocess/${seriesKey}`, {}),
    reprocessEpisode: (ratingKey: string) => useApi().post(`/api/markers/reprocess/episode/${ratingKey}`, {}),
  },
}