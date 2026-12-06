<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useThemeStore } from '@/stores/theme'
import { useLocaleStore } from '@/stores/locale'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import Icon from './Icon.vue'
import ThemeSelect from './ThemeSelect.vue'
import LocaleSelect from './LocaleSelect.vue'

const router = useRouter()
const route = useRoute()
const authStore = useAuthStore()
const themeStore = useThemeStore()
const localeStore = useLocaleStore()
const { t } = useI18n()

const mobileMenuOpen = ref(false)
const scrolled = ref(false)
const unreadNotifications = ref(0)

async function checkNotifications() {
  try {
    const res = await api.notifications?.list()
    if (res?.ok) {
      const data = await res.json()
      unreadNotifications.value = data.notifications?.filter((n: any) => !n.read).length || 0
    }
  } catch { /* ignore */ }
}

interface NavSection {
  path: string
  label: string
  icon: string
  badge?: string
}

const navSections: NavSection[] = [
  { path: '/', label: 'nav.dashboard', icon: 'LayoutDashboard' },
  { path: '/libraries', label: 'nav.libraries', icon: 'Database' },
  { path: '/trace', label: 'nav.trace', icon: 'Activity' },
  { path: '/telemetry', label: 'nav.telemetry', icon: 'FileText' },
  { path: '/settings', label: 'nav.settings', icon: 'Settings' },
  { path: '/notifications', label: 'nav.notifications', icon: 'Bell', badge: 'unreadNotifications' },
]

function getBadgeCount(field: string): number {
  return field === 'unreadNotifications' ? unreadNotifications.value : 0
}

const isActive = (path: string) => {
  if (path === '/') return route.path === '/'
  return route.path.startsWith(path)
}

function handleScroll() {
  scrolled.value = window.scrollY > 8
}

onMounted(async () => {
  window.addEventListener('scroll', handleScroll)
  await checkNotifications()
})

onUnmounted(() => {
  window.removeEventListener('scroll', handleScroll)
})

async function logout() {
  try {
    await authStore.logout()
  } catch (e) {
    console.error('[Navbar] Logout API error:', e)
  }
  // Use router.push to trigger router guard which verifies auth state
  await router.push('/login')
}
</script>

<template>
  <header
    :class="[
      'navbar fixed top-0 left-0 right-0 z-50 transition-all duration-200',
      scrolled ? 'bg-bg-primary/95 backdrop-blur-sm shadow-sm' : 'bg-transparent',
    ]"
    data-testid="navbar"
  >
    <div class="max-w-7xl mx-auto px-4">
      <div class="flex items-center justify-between h-14">
        <!-- Logo -->
        <router-link to="/" class="flex items-center gap-2 text-text-primary hover:opacity-80 transition-opacity" data-testid="navbar-logo">
          <Icon name="PlayCircle" :size="28" />
          <span class="font-semibold text-lg hidden sm:block">{{ t('app.name') }}</span>
        </router-link>

        <!-- Desktop Navigation -->
        <nav class="hidden md:flex items-center gap-1 px-2 py-1 bg-bg-tertiary rounded-full" data-testid="nav-pills">
          <template v-for="section in navSections" :key="section.path">
            <router-link
              :to="section.path"
              :class="[
                'nav-pill flex items-center gap-1.5 px-3 py-1.5 rounded-full text-sm font-medium transition-all duration-200',
                isActive(section.path)
                  ? 'bg-bg-primary text-text-primary shadow-sm'
                  : 'text-text-secondary hover:text-text-primary hover:bg-bg-secondary',
              ]"
              @click="mobileMenuOpen = false"
              :data-testid="`nav-pill-${section.path}`"
            >
              <Icon :name="section.icon" :size="18" />
              <span>{{ t(section.label) }}</span>
              <span
                v-if="section.badge && getBadgeCount(section.badge) > 0"
                class="badge badge-error text-xs min-w-[18px] h-[18px] flex items-center justify-center px-1"
              >
                {{ getBadgeCount(section.badge) }}
              </span>
            </router-link>
          </template>
        </nav>

        <!-- Right side: Theme, Locale, Logout (desktop) + Mobile menu button -->
        <div class="flex items-center gap-2">
          <!-- Desktop: Theme, Locale, Logout -->
          <div class="hidden md:flex items-center gap-1">
            <ThemeSelect data-testid="theme-select" />
            <LocaleSelect data-testid="locale-select" />
            <button
              class="btn btn-ghost p-2 rounded-lg flex items-center"
              @click="logout"
              :aria-label="t('auth.logout')"
              data-testid="logout-btn"
            >
              <Icon name="LogOut" :size="18" class="text-text-secondary" />
            </button>
          </div>

          <!-- Mobile: hamburger button -->
          <button
            class="md:hidden p-2 rounded-lg text-text-secondary hover:text-text-primary hover:bg-bg-tertiary transition-colors"
            @click="mobileMenuOpen = !mobileMenuOpen"
            aria-label="Menu"
            :aria-expanded="mobileMenuOpen"
          >
            <Icon :name="mobileMenuOpen ? 'X' : 'Menu'" :size="24" />
          </button>
        </div>
      </div>

      <!-- Mobile drawer -->
      <div
        v-show="mobileMenuOpen"
        class="md:hidden overflow-hidden transition-all duration-200 bg-bg-tertiary border-t border-border-faint"
      >
        <nav class="px-4 py-4 space-y-1">
          <!-- Navigation sections -->
          <template v-for="section in navSections" :key="section.path">
            <router-link
              :to="section.path"
              :class="[
                'flex items-center gap-3 px-3 py-2.5 rounded-lg text-base font-medium transition-colors',
                isActive(section.path)
                  ? 'bg-bg-primary text-text-primary'
                  : 'text-text-secondary hover:text-text-primary hover:bg-bg-secondary',
              ]"
              @click="mobileMenuOpen = false"
            >
              <Icon :name="section.icon" :size="22" />
              <span>{{ t(section.label) }}</span>
              <span
                v-if="section.badge && getBadgeCount(section.badge) > 0"
                class="badge badge-error text-xs min-w-[18px] h-[18px] flex items-center justify-center px-1 ml-auto"
              >
                {{ getBadgeCount(section.badge) }}
              </span>
            </router-link>
          </template>

          <!-- Divider -->
          <hr class="border-border-faint my-2" />

          <!-- Theme selector -->
          <ThemeSelect :inline="true" />

          <!-- Locale selector -->
          <LocaleSelect :inline="true" />

          <!-- Logout -->
          <button
            class="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-base font-medium text-text-secondary hover:text-text-primary hover:bg-bg-secondary transition-colors"
            @click="logout"
            :aria-label="t('auth.logout')"
            data-testid="logout-btn"
          >
            <Icon name="LogOut" :size="22" />
            <span>{{ t('auth.logout') }}</span>
          </button>
        </nav>
      </div>
    </div>
  </header>
</template>

<style scoped>
.nav-pill {
  position: relative;
}

.nav-pill::before {
  content: '';
  position: absolute;
  inset: 0;
  border-radius: inherit;
  background: inherit;
  z-index: -1;
}

@media (max-width: 767px) {
  .navbar {
    padding-top: 0.5rem;
    padding-bottom: 0.5rem;
  }
}
</style>