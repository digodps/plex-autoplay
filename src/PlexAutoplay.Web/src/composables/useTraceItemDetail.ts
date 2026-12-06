import { computed } from 'vue'

export interface MarkerDetail {
  introStartMs: number | null
  introEndMs: number | null
  creditsStartMs: number | null
  creditsEndMs: number | null
}

export interface TraceEntry {
  episodeKey?: string
  title?: string
  subtitle?: string
  libraryTitle?: string
  seriesTitle?: string
  seasonNumber?: number
  episodeNumber?: number
  status?: string
  timestamp?: string
  relativeTime?: string
  details?: string
  error?: string
  errorCode?: string
  traceId?: string
}

export function parseMarkerDetails(details: string | undefined | object): MarkerDetail | null {
  if (details === null || details === undefined) return null
  if (typeof details === 'object') return details as MarkerDetail
  try {
    const parsed = JSON.parse(details)
    return {
      introStartMs: parsed.introStartMs ?? null,
      introEndMs: parsed.introEndMs ?? null,
      creditsStartMs: parsed.creditsStartMs ?? null,
      creditsEndMs: parsed.creditsEndMs ?? null,
    } as MarkerDetail
  } catch {
    return null
  }
}

export function formatDuration(ms: number): string {
  if (ms < 1000) return `${ms}ms`
  const seconds = ms / 1000
  if (seconds < 60) return `${seconds.toFixed(1)}s`
  const mins = Math.floor(seconds / 60)
  const secs = (seconds % 60).toFixed(1)
  return `${mins}m ${secs}s`
}

export function formatTimestamp(ms: number): string {
  const seconds = Math.floor(ms / 1000)
  const mins = Math.floor(seconds / 60)
  const secs = seconds % 60
  return `${mins}:${secs.toString().padStart(2, '0')}`
}

export function getErrorInfo(entry: TraceEntry): { code: string, message: string } | null {
  if (!entry.error && !entry.errorCode) return null
  return {
    code: entry.errorCode || 'UNKNOWN',
    message: entry.error || 'Detalhes não disponíveis',
  }
}
