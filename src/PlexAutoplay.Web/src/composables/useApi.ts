import { useToast } from '@/composables/useToast'
import type { Router } from 'vue-router'

const API_BASE = import.meta.env.VITE_API_BASE_URL || ''

let _router: Router | null = null

export function setRouter(router: Router) {
  _router = router
}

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

let isRefreshing = false
let refreshPromise: Promise<Response> | null = null

async function refreshAccessToken(): Promise<Response> {
  const response = await fetch(buildUrl('/api/auth/refresh'), {
    method: 'POST',
    credentials: 'include',
  })
  return response
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<Response> {
  const { useAuthStore } = await import('@/stores/auth')
  const authStore = useAuthStore()
  const router = _router

  // Build headers map — use Record for mutable string-key access
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
  }

  // Merge any existing headers from options
  if (options.headers) {
    if (typeof options.headers === 'string') {
      // raw header string — skip merge
    } else if (Array.isArray(options.headers)) {
      // headers as array of tuples
      options.headers.forEach(([k, v]) => { headers[k] = v })
    } else if (options.headers instanceof Headers) {
      // Headers object
      for (const [k, v] of options.headers.entries()) { headers[k] = v }
    } else {
      // Record<string, string>
      Object.assign(headers, options.headers)
    }
  }

  // Send bearer token when available (primary mechanism)
  if (authStore.token) {
    headers['Authorization'] = `Bearer ${authStore.token}`
  }

  const response = await fetch(buildUrl(path, options.params), {
    ...options,
    headers,
    credentials: 'include',
  })

  // Handle 401 with silent token refresh (except for auth endpoints)
  if (response.status === 401 && !path.includes('/api/auth/')) {
    if (!isRefreshing) {
      isRefreshing = true
      refreshPromise = refreshAccessToken().finally(() => {
        isRefreshing = false
        refreshPromise = null
      })
    }

    try {
      const refreshResponse = await refreshPromise!
      if (refreshResponse.ok) {
        const retryResponse = await fetch(buildUrl(path, options.params), {
          ...options,
          headers,
          credentials: 'include',
        })
        return retryResponse
      }
    } catch {
      // Refresh failed - will fall through to logout
    }

    authStore.logout()
    const currentRouter = router!
    authStore.setRedirectPath(currentRouter.currentRoute?.value?.fullPath || '/')
    await currentRouter.push({ name: 'login' })
    return response
  }

  // Handle 429 with Retry-After header
  if (response.status === 429) {
    const retryAfter = response.headers.get('Retry-After')
    const seconds = retryAfter ? parseInt(retryAfter, 10) : 60
    const toast = useToast()
    toast.warning('Rate limit exceeded', `Retrying in ${seconds}s...`, seconds * 1000)

    const maxRetries = 3
    let retryCount = 0

    while (retryCount < maxRetries) {
      await new Promise(resolve => setTimeout(resolve, seconds * 1000))
      const retryResponse = await fetch(buildUrl(path, options.params), {
        ...options,
        headers,
        credentials: 'include',
      })

      if (retryResponse.status !== 429) {
        return retryResponse
      }
      retryCount++
      toast.info(`Retry ${retryCount}/${maxRetries}`, 'Please wait...')
    }

    toast.error('Rate limit exceeded', 'Please try again later.')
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
export interface ApiNamespace {
  auth: {
    login: (password: string) => Promise<Response>
    setupPassword: (password: string) => Promise<Response>
    setup: (data: { newPassword: string; plexUrl: string; plexToken: string; mediaRoots: string[] }) => Promise<Response>
    changePassword: (currentPassword: string, newPassword: string) => Promise<Response>
    me: () => Promise<Response>
    setupStatus: () => Promise<Response>
    logout: () => Promise<Response>
  }
  plex: {
    libraries: () => Promise<Response>
    identity: (plexUrl: string, plexToken: string) => Promise<Response>
  }
  series: {
    list: (sectionKey: string, params?: { page?: number; pageSize?: number; query?: string }) => Promise<Response>
    episodes: (sectionKey: string, seriesKey: string) => Promise<Response>
  }
  sessions: {
    list: () => Promise<Response>
  }
  dashboard: {
    summary: () => Promise<Response>,
    refresh: () => Promise<Response>
  }
  settings: {
    get: () => Promise<Response>
    update: (data: { plexUrl?: string; plexToken?: string; mediaRoots?: string[]; syncIntervalMinutes?: number; websocketEnabled?: boolean }) => Promise<Response>
  }
  theme: {
    get: () => Promise<Response>
    set: (data: { mode: 'light' | 'dark' | 'auto' }) => Promise<Response>
  }
  telemetry: {
    list: (params: { level?: string; traceId?: string; text?: string; page?: number; pageSize?: number }) => Promise<Response>
    stream: () => Promise<Response>
  }
  images: {
    proxy: (path: string) => string
  }
  sync: {
    run: (scope: string) => Promise<Response>
    cancel: () => Promise<Response>
    traceActive: () => Promise<Response>
    trace: (jobId: string) => Promise<Response>
    traceEntries: (jobId: string, options?: { limit?: number }) => Promise<Response>
  }
  filesystem: {
    directories: (path?: string) => Promise<Response>
  }
  markers: {
    sync: (mode?: string, libraryKey?: string, seriesKey?: string, episodeRatingKey?: string, scanMode?: string) => Promise<Response>
    get: (ratingKey: string) => Promise<Response>
    create: (data: { RatingKey: string; Kind: string; StartMs: number; EndMs: number }) => Promise<Response>
    update: (ratingKey: string, kind: string, data: { StartMs: number; EndMs: number }) => Promise<Response>
    delete: (ratingKey: string, kind: string) => Promise<Response>
  }
  notifications: {
    list: () => Promise<Response>
    markAsRead: (data: { ids: string[] }) => Promise<Response>
    markAllAsRead: () => Promise<Response>
    delete: (id: string) => Promise<Response>
    clearAll: () => Promise<Response>
  }
}

export const api: ApiNamespace = {
  auth: {
    login: (password: string) => useApi().post('/api/auth/login', { password }),
    setupPassword: (password: string) => useApi().post('/api/auth/setup/password', { password }),
    setup: (data: { newPassword: string; plexUrl: string; plexToken: string; mediaRoots: string[] }) =>
      useApi().post('/api/auth/setup', data),
    changePassword: (currentPassword: string, newPassword: string) =>
      useApi().put('/api/auth/password', { currentPassword, newPassword }),
    me: () => useApi().get('/api/auth/me'),
    setupStatus: () => useApi().get('/api/auth/setup/status'),
    logout: () => useApi().post('/api/auth/logout', {}),
  },

  plex: {
    libraries: () => useApi().get('/api/plex/libraries'),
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
    refresh: () => useApi().post('/api/dashboard/refresh', {}),
  },

  settings: {
    get: () => useApi().get('/api/settings'),
    update: (data: { plexUrl?: string; plexToken?: string; mediaRoots?: string[]; syncIntervalMinutes?: number; websocketEnabled?: boolean }) =>
      useApi().put('/api/settings', {
        plex_url: data.plexUrl,
        plex_token: data.plexToken,
        media_roots: data.mediaRoots,
        sync_interval_minutes: data.syncIntervalMinutes,
        websocket_enabled: data.websocketEnabled,
      }),
  },

  theme: {
    get: () => useApi().get('/api/theme'),
    set: (data: { mode: 'light' | 'dark' | 'auto' }) =>
      useApi().put('/api/theme', {
        mode: data.mode === 'auto' ? 'system' : data.mode,
      }),
  },

  telemetry: {
    list: (params: { level?: string; traceId?: string; text?: string; page?: number; pageSize?: number }) =>
      useApi().get('/api/telemetry/logs', params),
    stream: () => useApi().get('/api/telemetry/logs/stream'),
  },

  images: {
    proxy: (path: string) => `${API_BASE}/api/images/${path}`,
  },

  sync: {
    run: (scope: string) => useApi().post('/api/sync/run', { scope }),
    cancel: () => useApi().post('/api/sync/cancel', {}),
    traceActive: () => useApi().get('/api/sync/trace/active'),
    trace: (jobId: string) => useApi().get(`/api/sync/trace/${jobId}`),
    traceEntries: (jobId: string, options?: { limit?: number }) =>
      useApi().get(`/api/sync/trace/${jobId}/entries`, options),
  },

  filesystem: {
    directories: (path?: string) => useApi().get('/api/filesystem/directories', { path }),
  },

  markers: {
    sync: (mode = 'All', libraryKey?: string, seriesKey?: string, episodeRatingKey?: string, scanMode?: string) =>
      useApi().post('/api/sync/run', {
        Mode: mode,
        LibraryKey: libraryKey,
        SeriesKey: seriesKey,
        EpisodeRatingKey: episodeRatingKey,
        ScanMode: scanMode ?? 'Default',
      }),
    get: (ratingKey: string) => useApi().get(`/api/markers/${ratingKey}`),
    create: (data: { RatingKey: string; Kind: string; StartMs: number; EndMs: number }) =>
      useApi().post('/api/markers', data),
    update: (ratingKey: string, kind: string, data: { StartMs: number; EndMs: number }) =>
      useApi().put(`/api/markers/${ratingKey}/${kind}`, data),
    delete: (ratingKey: string, kind: string) => useApi().delete(`/api/markers/${kind}/${ratingKey}`),
  },

  notifications: {
    list: () => useApi().get('/api/notifications'),
    markAsRead: (data: { ids: string[] }) =>
      useApi().post('/api/notifications/read', data),
    markAllAsRead: () =>
      useApi().post('/api/notifications/read-all', {}),
    delete: (id: string) =>
      useApi().delete(`/api/notifications/${id}`),
    clearAll: () =>
      useApi().delete('/api/notifications'),
  },
}
