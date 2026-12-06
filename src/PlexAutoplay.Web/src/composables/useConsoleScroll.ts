import { ref, onMounted, onUnmounted, type Ref } from 'vue'

export interface UseConsoleScrollReturn {
  autoFollowing: Ref<boolean>
  scrollTarget: Ref<HTMLElement | null>
  scrollToBottom: () => void
  handleScroll: () => void
  resumeAutoFollow: () => void
}

export function useConsoleScroll(autoFollow = true, scrollThreshold = 50) {
  const autoFollowing = ref(autoFollow)
  const scrollTarget = ref<HTMLElement | null>(null)

  function scrollToBottom() {
    if (!autoFollowing.value || !scrollTarget.value) return
    scrollTarget.value.scrollTop = scrollTarget.value.scrollHeight
  }

  function handleScroll() {
    if (!scrollTarget.value) return
    const el = scrollTarget.value
    // Debounce to avoid jitter
    setTimeout(() => {
      // User scrolled up → pause auto-follow
      const distanceFromBottom = el.scrollHeight - el.scrollTop - el.clientHeight
      autoFollowing.value = distanceFromBottom < scrollThreshold
    }, 100)
  }

  function resumeAutoFollow() {
    autoFollowing.value = true
    scrollToBottom()
  }

  return {
    autoFollowing,
    scrollTarget,
    scrollToBottom,
    handleScroll,
    resumeAutoFollow
  }
}
