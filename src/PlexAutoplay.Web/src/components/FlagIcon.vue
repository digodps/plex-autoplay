<script setup lang="ts">
interface Props {
  code: string
  size?: number
  strokeWidth?: number
  class?: string
}

withDefaults(defineProps<Props>(), {
  size: 20,
  strokeWidth: 2,
})
</script>

<template>
  <svg
    :width="size"
    :height="size"
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    :stroke-width="strokeWidth"
    stroke-linecap="round"
    stroke-linejoin="round"
    :class="class"
    aria-hidden="true"
  >
    <defs>
      <style>
        .flag-inner { stroke-width: 1.2; }
      </style>
    </defs>

    <!-- pt-BR: Brazil -->
    <template v-if="code === 'pt-BR'">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path class="flag-inner" d="M12 8.2 18.4 12 12 15.8 5.6 12z" />
      <circle class="flag-inner" cx="12" cy="12" r="2.3" />
    </template>

    <!-- en: United States -->
    <template v-else-if="code === 'en'">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path class="flag-inner" d="M11 12h10M11 15h10M3 9h18" />
      <path class="flag-inner" d="M3 7a2 2 0 0 1 2-2h6v7H3z" />
    </template>

    <!-- es: Spain -->
    <template v-else-if="code === 'es'">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path class="flag-inner" d="M3 9.5h18M3 14.5h18" />
      <path class="flag-inner" d="M6.5 9.5v5" />
    </template>

    <!-- fallback -->
    <template v-else>
      <rect x="3" y="5" width="18" height="14" rx="2" />
    </template>
  </svg>
</template>
