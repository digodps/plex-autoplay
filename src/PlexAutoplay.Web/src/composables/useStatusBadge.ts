export function getStatusBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    processing: 'badge-info animate-pulse',
    detected: 'badge-success',
    skipped: 'badge-ghost',
    error: 'badge-error',
    queued: 'badge-info',
    running: 'badge-warning animate-pulse',
    completed: 'badge-success',
    failed: 'badge-error',
    cancelled: 'badge-ghost',
    interrupted: 'badge-error',
  }
  return classes[status] || 'badge-ghost'
}

export function getEpisodeStatusIcon(status: string | undefined): string {
  switch (status) {
    case 'processing': return '⏳'
    case 'detected': return '✅'
    case 'skipped': return '⏭'
    case 'error': return '❌'
    default: return '📋'
  }
}

export function getMarkerBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    detected: 'badge-success',
    skipped: 'badge-info',
    error: 'badge-error',
    none: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}
