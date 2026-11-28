<script setup lang="ts">
interface Props {
  padded?: boolean
  hover?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  padded: true,
  hover: false,
})
</script>

<template>
  <div
    class="card transition-colors duration-150"
    :class="{
      'p-6': padded,
      'hover:bg-[var(--color-bg-tertiary)] cursor-pointer': hover,
      'hover:shadow-md transition-shadow': hover,
    }"
  >
    <slot />
  </div>
</template>