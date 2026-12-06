namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Resultado da tentativa de enfileiramento.
/// </summary>
public sealed record EnqueueResult
{
    public bool Success { get; }
    public string? EventId { get; }
    public string? Error { get; }

    private EnqueueResult(bool success, string? eventId, string? error)
    {
        Success = success;
        EventId = eventId;
        Error = error;
    }

    public static EnqueueResult Ok(string eventId) => new(true, eventId, null);
    public static EnqueueResult Failure(string eventId, string error) => new(false, eventId, error);
}
