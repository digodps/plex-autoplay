<script setup lang="ts">
import { ref, computed, useAttrs } from 'vue'
import Icon from './Icon.vue'

defineOptions({ inheritAttrs: false })
const props = defineProps({
  modelValue: String,
  autocomplete: String,
  placeholder: String,
  disabled: Boolean,
})
const emit = defineEmits(['update:modelValue'])
const attrs = useAttrs()

const show = ref(false)

function toggle() {
  show.value = !show.value
}

const inputAttrs = computed(() => ({
  autocomplete: props.autocomplete,
  placeholder: props.placeholder,
  disabled: props.disabled,
  'data-testid': attrs['data-testid'],
}))
</script>

<template>
  <div class="relative">
    <input
      :type="show ? 'text' : 'password'"
      :value="props.modelValue"
      @input="emit('update:modelValue', ($event.target as HTMLInputElement).value)"
      class="input"
      :style="{ paddingRight: '40px' }"
      v-bind="inputAttrs"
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