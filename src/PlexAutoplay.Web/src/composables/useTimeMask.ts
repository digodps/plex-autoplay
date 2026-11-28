export function useTimeMask() {
  function formatInput(value: string): string {
    // Only keep digits
    const digits = value.replace(/\D/g, '').slice(0, 4)
    
    if (digits.length === 0) return ''
    if (digits.length <= 2) return digits // 1-2 digits: just seconds
    
    // 3-4 digits: MM:SS format
    const mins = digits.slice(0, -2).padStart(2, '0')
    const secs = digits.slice(-2).padStart(2, '0')
    return `${mins}:${secs}`
  }

  function parseToMs(value: string): number {
    const formatted = formatInput(value)
    if (!formatted) return 0
    
    const parts = formatted.split(':').map(Number)
    if (parts.length === 2) {
      return (parts[0] * 60 + parts[1]) * 1000
    }
    // seconds only (1-2 digits)
    if (parts.length === 1) {
      return parts[0] * 1000
    }
    return 0
  }

  function handleInput(e: Event) {
    const input = e.target as HTMLInputElement
    const cursorPos = input.selectionStart
    const oldValue = input.value
    const newValue = formatInput(oldValue)
    
    if (newValue !== oldValue) {
      input.value = newValue
      // Dispatch input event for v-model
      input.dispatchEvent(new Event('input', { bubbles: true }))
    }
  }

  function handleKeydown(e: KeyboardEvent) {
    const allowed = ['Backspace', 'Delete', 'ArrowLeft', 'ArrowRight', 'Tab', 'Home', 'End']
    if (allowed.includes(e.key)) return
    if (e.ctrlKey || e.metaKey) return // Allow copy/paste
    if (!/^\d$/.test(e.key)) {
      e.preventDefault()
    }
  }

  function handlePaste(e: ClipboardEvent) {
    e.preventDefault()
    const text = e.clipboardData?.getData('text') || ''
    const digits = text.replace(/\D/g, '').slice(0, 4)
    const input = e.target as HTMLInputElement
    input.value = formatInput(digits)
    input.dispatchEvent(new Event('input', { bubbles: true }))
  }

  return {
    formatInput,
    parseToMs,
    handleInput,
    handleKeydown,
    handlePaste,
  }
}