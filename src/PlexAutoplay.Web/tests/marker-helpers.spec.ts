import { describe, it, expect } from 'vitest'

function parseTimeInput(value: string): number {
  const parts = value.split(':').filter(Boolean).map(Number)
  if (parts.length === 2) return (parts[0] * 60 + parts[1]) * 1000
  if (parts.length === 3) return (parts[0] * 3600 + parts[1] * 60 + parts[2]) * 1000
  return 0
}

describe('parseTimeInput', () => {
  // MM:SS parsing
  it('parses 0:30 = 30s', () => {
    expect(parseTimeInput('0:30')).toBe(30000)
  })

  it('parses 1:45 = 105s', () => {
    expect(parseTimeInput('1:45')).toBe(105000)
  })

  it('parses 10:05 = 605s', () => {
    expect(parseTimeInput('10:05')).toBe(605000)
  })

  // HH:MM:SS parsing
  it('parses 1:02:15 = 3735s', () => {
    expect(parseTimeInput('1:02:15')).toBe(3735000)
  })

  it('parses 0:05:30 = 330s', () => {
    expect(parseTimeInput('0:05:30')).toBe(330000)
  })

  // edge cases
  it('returns 0 for empty', () => {
    expect(parseTimeInput('')).toBe(0)
  })

  it('returns 0 for zero', () => {
    expect(parseTimeInput('0:00')).toBe(0)
  })

  it('handles invalid input', () => {
    expect(parseTimeInput('invalid')).toBe(0)
  })

  it('handles single number as 0 (invalid format)', () => {
    expect(parseTimeInput('5')).toBe(0)
  })
})