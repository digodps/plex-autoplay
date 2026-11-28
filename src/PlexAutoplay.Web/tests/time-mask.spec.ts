function formatInput(value: string): string {
  const digits = value.replace(/\D/g, '').slice(0, 4)
  if (digits.length === 0) return ''
  if (digits.length <= 2) return digits
  const mins = digits.slice(0, -2).padStart(2, '0')
  const secs = digits.slice(-2).padStart(2, '0')
  return `${mins}:${secs}`
}

function parseToMs(value: string): number {
  const formatted = formatInput(value)
  if (!formatted) return 0
  const parts = formatted.split(':').map(Number)
  if (parts.length === 2) return (parts[0] * 60 + parts[1]) * 1000
  if (parts.length === 1) return parts[0] * 1000
  return 0
}

// formatInput tests
console.assert(formatInput('') === '', 'empty')
console.assert(formatInput('1') === '1', '1 digit')
console.assert(formatInput('12') === '12', '2 digits')
console.assert(formatInput('123') === '01:23', '3 digits -> 01:23')
console.assert(formatInput('1234') === '12:34', '4 digits -> 12:34')
console.assert(formatInput('12345') === '12:34', '5 digits truncated to 12:34')
console.assert(formatInput('abc') === '', 'non-digits removed')
console.assert(formatInput('1a2b') === '12', 'mixed filtered')
console.assert(formatInput('1:23') === '01:23', 'colon removed then formatted to 01:23')
console.assert(formatInput('01:23') === '01:23', 'already formatted stays')

// parseToMs tests
console.assert(parseToMs('') === 0, 'empty = 0')
console.assert(parseToMs('123') === 83000, '123 -> 01:23 = 83s')
console.assert(parseToMs('1234') === 754000, '1234 -> 12:34 = 754s')
console.assert(parseToMs('01:23') === 83000, '01:23 = 83s')
console.assert(parseToMs('12:34') === 754000, '12:34 = 754s')
console.assert(parseToMs('90') === 90000, '90 -> 90s (no colon = seconds)')
console.assert(parseToMs('01:30') === 90000, '01:30 = 90s')

console.log('All time mask checks passed')