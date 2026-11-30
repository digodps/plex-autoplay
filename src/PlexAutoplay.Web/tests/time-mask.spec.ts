import { describe, it, expect } from 'vitest'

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

describe('formatInput', () => {
  it('returns empty string for empty input', () => {
    expect(formatInput('')).toBe('')
  })

  it('returns single digit as is', () => {
    expect(formatInput('1')).toBe('1')
  })

  it('returns two digits as is', () => {
    expect(formatInput('12')).toBe('12')
  })

  it('formats 3 digits to MM:SS', () => {
    expect(formatInput('123')).toBe('01:23')
  })

  it('formats 4 digits to MM:SS', () => {
    expect(formatInput('1234')).toBe('12:34')
  })

  it('truncates 5 digits to 4', () => {
    expect(formatInput('12345')).toBe('12:34')
  })

  it('removes non-digits', () => {
    expect(formatInput('abc')).toBe('')
  })

  it('filters mixed input', () => {
    expect(formatInput('1a2b')).toBe('12')
  })

  it('removes colon then formats', () => {
    expect(formatInput('1:23')).toBe('01:23')
  })

  it('keeps already formatted', () => {
    expect(formatInput('01:23')).toBe('01:23')
  })
})

describe('parseToMs', () => {
  it('returns 0 for empty', () => {
    expect(parseToMs('')).toBe(0)
  })

  it('parses 123 as 01:23 = 83s', () => {
    expect(parseToMs('123')).toBe(83000)
  })

  it('parses 1234 as 12:34 = 754s', () => {
    expect(parseToMs('1234')).toBe(754000)
  })

  it('parses 01:23 as 83s', () => {
    expect(parseToMs('01:23')).toBe(83000)
  })

  it('parses 12:34 as 754s', () => {
    expect(parseToMs('12:34')).toBe(754000)
  })

  it('parses 90 as 90s (no colon = seconds)', () => {
    expect(parseToMs('90')).toBe(90000)
  })

  it('parses 01:30 as 90s', () => {
    expect(parseToMs('01:30')).toBe(90000)
  })
})