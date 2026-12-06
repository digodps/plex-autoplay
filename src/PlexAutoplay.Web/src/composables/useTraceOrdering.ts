export type EventType = 'processing' | 'detected' | 'skipped' | 'error'

export const STATUS_PRIORITY: Record<string, number> = {
  error: 0,
  processing: 1,
  running: 1,
  detected: 2,
  skipped: 3,
}

export function useTraceOrdering() {
  function statusPriority(status?: string): number {
    const normalized = status?.toLowerCase() ?? ''
    const priority = STATUS_PRIORITY[normalized]
    if (priority === undefined) {
      console.warn(`[useTraceOrdering] Status não mapeado: "${status}", usando prioridade padrão (99)`)
    }
    return priority ?? 99
  }

  function orderEntries<T extends { status?: string; timestamp?: string }>(
    entries: T[],
    sortBy: 'status' | 'timestamp' | 'none' = 'status'
  ): T[] {
    const sorted = entries.map(e => ({
      ...e,
      _ts: Date.parse(e.timestamp ?? '0')
    }))
    if (sortBy === 'status') {
      sorted.sort((a, b) => {
        const priorityA = statusPriority(a.status)
        const priorityB = statusPriority(b.status)
        if (priorityA !== priorityB) return priorityA - priorityB
        return (b as any)._ts - (a as any)._ts
      })
    }
    return sorted.map(({ _ts, ...rest }: { _ts: number } & T) => rest as unknown as T)
  }

  return { statusPriority, orderEntries }
}
