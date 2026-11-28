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
    class="card"
    :class="{
      'p-6': padded,
      'hover:shadow-md transition-shadow cursor-pointer': hover,
    }"
  >
    <slot />
  </div>
</template>