import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/login',
      name: 'login',
      component: () => import('@/views/LoginView.vue'),
      meta: { public: true },
    },
    {
      path: '/setup',
      name: 'setup',
      component: () => import('@/views/SetupView.vue'),
      meta: { public: true },
    },
    {
      path: '/change-password',
      name: 'change-password',
      component: () => import('@/views/ChangePasswordView.vue'),
      meta: { requiresAuth: true },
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
        },
        {
          path: 'libraries',
          name: 'libraries',
          component: () => import('@/views/LibrariesView.vue'),
        },
        {
          path: 'series',
          name: 'series',
          component: () => import('@/views/SeriesView.vue'),
        },
        {
          path: 'series/:seriesKey',
          name: 'series-detail',
          component: () => import('@/views/SeriesDetailView.vue'),
          props: true,
        },
        {
          path: 'markers',
          name: 'markers',
          component: () => import('@/views/MarkersView.vue'),
        },
        {
          path: 'settings',
          name: 'settings',
          component: () => import('@/views/SettingsView.vue'),
        },
      ],
    },
    // Catch-all redirect
    {
      path: '/:pathMatch(.*)*',
      redirect: '/',
    },
  ],
})

router.beforeEach(async (to, from, next) => {
  const authStore = useAuthStore()

  // Initialize auth if not already done
  if (!authStore.token && localStorage.getItem('auth_token')) {
    await authStore.checkAuth()
  }

  const isPublic = to.matched.some(record => record.meta.public)
  const requiresAuth = to.matched.some(record => record.meta.requiresAuth)

  if (isPublic) {
    // If already authenticated, redirect to dashboard
    if (authStore.isAuthenticated && (to.name === 'login' || to.name === 'setup')) {
      if (to.name === 'setup' && !authStore.isSetupComplete) {
        return next() // Allow setup if not complete
      }
      return next({ name: 'dashboard' })
    }
    return next()
  }

  if (requiresAuth) {
    if (!authStore.isAuthenticated) {
      // Check setup status
      const needsSetup = await authStore.checkSetupStatus()
      return next({ name: needsSetup ? 'setup' : 'login' })
    }

    if (!authStore.isSetupComplete) {
      return next({ name: 'setup' })
    }

    return next()
  }

  next()
})

export default router