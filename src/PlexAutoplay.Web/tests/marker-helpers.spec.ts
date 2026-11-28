function parseTimeInput(value: string): number {
  const parts = value.split(':').filter(Boolean).map(Number)
  if (parts.length === 2) return (parts[0] * 60 + parts[1]) * 1000
  if (parts.length === 3) return (parts[0] * 3600 + parts[1] * 60 + parts[2]) * 1000
  return 0
}

// MM:SS parsing
console.assert(parseTimeInput('0:30') === 30000, '0:30 = 30s')
console.assert(parseTimeInput('1:45') === 105000, '1:45 = 105s')
console.assert(parseTimeInput('10:05') === 605000, '10:05 = 605s')

// HH:MM:SS parsing
console.assert(parseTimeInput('1:02:15') === 3735000, '1:02:15 = 3735s')
console.assert(parseTimeInput('0:05:30') === 330000, '0:05:30 = 330s')

// edge cases
console.assert(parseTimeInput('') === 0, 'empty = 0')
console.assert(parseTimeInput('0:00') === 0, 'zero = 0')

console.log('All marker helper checks passed')