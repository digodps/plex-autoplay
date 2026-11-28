<script setup lang="ts">
import { ref } from 'vue'
import Icon from './Icon.vue'

defineOptions({ inheritAttrs: false })
const model = defineModel<string>()

const show = ref(false)

function toggle() {
  show.value = !show.value
}
</script>

<template>
  <div class="relative">
    <input
      v-bind="$attrs"
      :type="show ? 'text' : 'password'"
      v-model="model"
      class="input"
      :style="{ paddingRight: '40px' }"
    />
    <button
      type="button"
      class="absolute inset-y-0 right-0 flex items-center pr-3 text-text-muted hover:text-text-primary"
      @click="toggle"
      :aria-label="show ? $t('auth.hidePassword') : $t('auth.showPassword')"
      tabindex="-1"
    >
      <Icon :name="show ? 'EyeOff' : 'Eye'" :size="18" />
    </button>
  </div>
</template>