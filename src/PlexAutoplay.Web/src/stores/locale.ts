import { defineStore } from 'pinia'
import { ref, watch } from 'vue'
import { i18n } from '@/i18n'

type Locale = 'pt-BR' | 'en' | 'es'

export const useLocaleStore = defineStore('locale', () => {
  const currentLocale = ref<Locale>('pt-BR')

  function setLocale(locale: Locale) {
    currentLocale.value = locale
    i18n.global.locale.value = locale
    localStorage.setItem('locale', locale)
  }

  function init() {
    const stored = localStorage.getItem('locale') as Locale | null
    if (stored && ['pt-BR', 'en', 'es'].includes(stored)) {
      currentLocale.value = stored
      i18n.global.locale.value = stored
    }
  }

  watch(currentLocale, (newLocale) => {
    i18n.global.locale.value = newLocale
    localStorage.setItem('locale', newLocale)
  })

  return {
    currentLocale,
    setLocale,
    init,
  }
})