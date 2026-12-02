import './style.css'
import '@fontsource-variable/inter'

import { createApp } from 'vue'
import { createPinia } from 'pinia'

import App from './App.vue'
import router from './router'
import { i18n } from './i18n'
import { setRouter } from './composables/useApi'

import { useThemeStore } from './stores/theme'
import { useLocaleStore } from './stores/locale'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)
app.use(i18n)

// Register router for useApi (inject() only works inside setup())
setRouter(router)

// Initialize theme and locale after Pinia is installed
const themeStore = useThemeStore()
const localeStore = useLocaleStore()

themeStore.init()
localeStore.init()

app.mount('#app')