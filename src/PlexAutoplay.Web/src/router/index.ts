import { createRouter, createWebHistory, type RouteLocationNormalizedGeneric } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { i18n } from '@/i18n'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/login',
      name: 'login',
      component: () => import('@/views/LoginView.vue'),
      meta: { public: true, title: 'auth.login' },
    },
    {
      path: '/setup',
      name: 'setup',
      component: () => import('@/views/SetupView.vue'),
      meta: { public: true, title: 'auth.setupTitle' },
    },
    {
      path: '/change-password',
      name: 'change-password',
      component: () => import('@/views/ChangePasswordView.vue'),
      meta: { requiresAuth: true, title: 'settings.changePassword' },
    },
    {
      path: '/',
      component: () => import('@/layouts/DefaultLayout.vue'),
      meta: { requiresAuth: true },
      children: [
        {
          path: '',
          name: 'dashboard',
          component: () => import('@/views/DashboardView.vue'),
          meta: { title: 'dashboard.title' },
        },
        {
          path: 'libraries',
          name: 'libraries',
          component: () => import('@/views/LibrariesView.vue'),
          meta: { title: 'libraries.title' },
        },
        {
          path: 'settings',
          name: 'settings',
          component: () => import('@/views/SettingsView.vue'),
          meta: { title: 'settings.title' },
        },
        {
          path: 'libraries/:libraryKey/series',
          name: 'library-series',
          component: () => import('@/views/SeriesListView.vue'),
          props: (route: RouteLocationNormalizedGeneric) => ({ libraryKey: route.params.libraryKey, libraryTitle: route.query.title }),
          meta: { title: (route: RouteLocationNormalizedGeneric) => route.query.title ? 'series.titleWithLibrary' : 'libraries.title' },
        },
        {
          path: 'libraries/:libraryKey/series/:seriesKey/markers',
          name: 'series-markers',
          component: () => import('@/views/SeriesMarkersView.vue'),
          props: (route: RouteLocationNormalizedGeneric) => ({ libraryKey: route.params.libraryKey, seriesKey: route.params.seriesKey, seriesTitle: route.query.seriesTitle, libraryTitle: route.query.libraryTitle }),
          meta: { title: (route: RouteLocationNormalizedGeneric) => route.query.seriesTitle ? 'series.markersTitle' : 'nav.libraries' },
        },
        {
          path: 'trace',
          name: 'trace',
          component: () => import('@/views/TraceView.vue'),
          meta: { title: 'nav.trace' },
        },
        {
          path: 'telemetry',
          name: 'telemetry',
          component: () => import('@/views/TelemetryView.vue'),
          meta: { title: 'nav.telemetry' },
        },
        {
          path: 'notifications',
          name: 'notifications',
          component: () => import('@/views/NotificationsView.vue'),
          meta: { title: 'nav.notifications' },
        },
        {
          path: 'logs',
          redirect: { name: 'telemetry' },
        },
      ],
    },
    // Catch-all redirect
    {
      path: '/:pathMatch(.*)*',
      redirect: '/',
      meta: { title: 'dashboard.title' },
    },
  ],
})

router.beforeEach(async (to, from, next) => {
  const authStore = useAuthStore()

  // Detect redirect loops: if navigating to dashboard and already came from a redirect to dashboard
  if (to.name === 'dashboard' && from.name === 'dashboard') {
    return next('/')
  }

  // Always verify auth state on navigation (handles stale token after cookie clear)
  const authResult = await authStore.checkAuth()

  const isPublic = to.matched.some(record => record.meta.public)
  const requiresAuth = to.matched.some(record => record.meta.requiresAuth)

  if (isPublic) {
    // If already authenticated and on login page, redirect to dashboard
    if (authStore.isAuthenticated && to.name === 'login') {
      if (!authStore.isSetupComplete) {
        return next({ name: 'setup' })
      }
      return next('/')
    }
    return next()
  }

  // Handle root path explicitly: redirect to login or setup if not authenticated
  if (to.path === '/') {
    if (!authStore.isAuthenticated) {
      const needsSetup = await authStore.checkSetupStatus()
      if (needsSetup) {
        return next({ name: 'setup' })
      }
      return next({ name: 'login' })
    }
    if (!authStore.isSetupComplete) {
      return next({ name: 'setup' })
    }
    // Already authenticated and setup complete — let router resolve '/' to dashboard
    return next()
  }

  if (requiresAuth) {
    if (!authStore.isAuthenticated) {
      const needsSetup = await authStore.checkSetupStatus()
      if (needsSetup) {
        return next({ name: 'setup' })
      }
      // Only save redirect path for non-root destinations
      if (to.fullPath !== '/') {
        authStore.setRedirectPath(to.fullPath)
      }
      return next({ name: 'login' })
    }

    if (!authStore.isSetupComplete) {
      return next({ name: 'setup' })
    }

    return next()
  }

  next()
})

// Dynamic document title based on route meta
router.afterEach((to) => {
  const t = i18n.global.t
  const appName = t('app.name')

  // Find the deepest matched route with a title
  let titleKey: string | ((route: RouteLocationNormalizedGeneric) => string) | undefined
  for (const record of to.matched.slice().reverse()) {
    if (record.meta.title) {
      titleKey = record.meta.title as string | ((route: RouteLocationNormalizedGeneric) => string)
      break
    }
  }

  let pageTitle = appName
  if (titleKey) {
    if (typeof titleKey === 'function') {
      const resolvedKey = titleKey(to)
      pageTitle = `${t(resolvedKey, { title: to.query.title as string || to.query.seriesTitle as string || to.query.libraryTitle as string })} - ${appName}`
    } else {
      pageTitle = `${t(titleKey)} - ${appName}`
    }
  }

  document.title = pageTitle
})

export default router