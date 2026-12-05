import { ref, onMounted, onUnmounted } from 'vue'

export function useConsoleScroll(autoFollow = true) {
  const autoFollowing = ref(autoFollow)
  const scrollTarget = ref<HTMLElement | null>(null)

  function scrollToBottom() {
    if (!autoFollowing.value || !scrollTarget.value) return
    scrollTarget.value.scrollTop = scrollTarget.value.scrollHeight
  }

  function handleScroll() {
    if (!scrollTarget.value) return
    const el = scrollTarget.value
    // User scrolled up → pause auto-follow
    const threshold = 50 // px from bottom
    const distanceFromBottom = el.scrollHeight - el.scrollTop - el.clientHeight
    autoFollowing.value = distanceFromBottom < threshold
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
