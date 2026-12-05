using Serilog.Core;
using Serilog.Events;

namespace PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// Serilog sink that writes structured log entries into the in-memory telemetry ring buffer
/// for real-time SSE streaming to the web UI.
/// </summary>
public sealed class TelemetryLogSink : ILogEventSink
{
    private readonly IMemoryLogBuffer _buffer;

    public TelemetryLogSink(IMemoryLogBuffer buffer)
    {
        _buffer = buffer;
    }

    public void Emit(LogEvent logEvent)
    {
        try
        {
            var properties = new Dictionary<string, object>();

            foreach (var prop in logEvent.Properties)
            {
                properties[prop.Key] = FormatPropertyValue(prop.Value);
            }

            // Enrich with OpenTelemetry trace/span IDs if available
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
}

/// <summary>
/// Serilog configuration extension to add the telemetry log sink.
/// </summary>
public static class TelemetrySinkExtensions
{
    /// <summary>
    /// Adds the telemetry log sink that writes all Serilog events into the in-memory ring buffer.
    /// </summary>
    public static LoggerConfiguration TelemetryLogBuffer(
        this LoggerSinkConfiguration sinkConfiguration,
        IMemoryLogBuffer buffer,
        LogEventLevel minimumLevel = LogEventLevel.Verbose)
    {
        if (sinkConfiguration is null)
            throw new ArgumentNullException(nameof(sinkConfiguration));

        return sinkConfiguration.Sink(new TelemetryLogSink(buffer), minimumLevel);
    }
}
