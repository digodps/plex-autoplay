// Telemetry log entry type — mirrors the .NET DTO from TelemetryLogEntry.cs
export interface TelemetryLogEntry {
  timestamp: string
  level: string
  message: string
  traceId?: string
  spanId?: string
  properties?: Record<string, unknown>
}
