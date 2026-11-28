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
    if (authStore.isAuthenticated && to.name === 'login') {
      return next({ name: 'dashboard' })
    }
    return next()
  }

  if (requiresAuth) {
    if (!authStore.isAuthenticated) {
      // Check setup status - if setup needed, allow access to dashboard but show modal
      const needsSetup = await authStore.checkSetupStatus()
      if (needsSetup) {
        authStore.showSetupModal = true
        return to.name === 'dashboard' ? next() : next({ name: 'dashboard' })
      }
      return next({ name: 'login' })
    }

    if (!authStore.isSetupComplete) {
      authStore.showSetupModal = true
      return next({ name: 'dashboard' })
    }

    return next()
  }

  next()
})

export default router