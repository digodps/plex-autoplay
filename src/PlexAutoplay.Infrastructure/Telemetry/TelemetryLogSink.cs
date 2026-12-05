using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// Serilog sink that writes every log event into the in-memory telemetry ring buffer
/// for real-time SSE streaming to the web UI.
/// </summary>
public sealed class TelemetryLogSink : ILogEventSink, IDisposable
{
    private readonly IMemoryLogBuffer _buffer;
    private bool _disposed;

    public TelemetryLogSink(IMemoryLogBuffer buffer)
    {
        _buffer = buffer;
    }

    public void Emit(LogEvent logEvent)
    {
        if (_disposed || logEvent is null)
            return;

        try
        {
            var properties = new Dictionary<string, object>();

            foreach (var prop in logEvent.Properties)
            {
                properties[prop.Key] = FormatPropertyValue(prop.Value);
            }

            var traceId = Activity.Current?.TraceId.ToString();
            var spanId = Activity.Current?.SpanId.ToString();

            var entry = new TelemetryLogEntry
            {
                Timestamp = logEvent.Timestamp.UtcDateTime,
                Level = logEvent.Level.ToString().ToUpperInvariant(),
                Message = logEvent.RenderMessage(),
                TraceId = traceId,
                SpanId = spanId,
                Properties = properties.Count > 0 ? properties : null
            };

            _ = _buffer.WriteAsync(entry);
        }
        catch
        {
            // Never let sink failures break the application
        }
    }

    private static object FormatPropertyValue(LogEventPropertyValue value)
    {
        return value switch
        {
            ScalarValue sv => sv.Value ?? string.Empty,
            StructureValue structVal => structVal.Properties.ToDictionary(
                p => p.Name,
                p => FormatPropertyValue(p.Value)),
            SequenceValue seqVal => seqVal.Elements.Select(FormatPropertyValue).ToList(),
            DictionaryValue dictVal => dictVal.Elements.Select(kv =>
                new { Key = FormatPropertyValue(kv.Key), Value = FormatPropertyValue(kv.Value) }).ToList(),
            _ => value.ToString() ?? string.Empty
        };
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
