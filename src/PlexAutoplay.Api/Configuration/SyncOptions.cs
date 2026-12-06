namespace PlexAutoplay.Api.Configuration;

public class SyncOptions
{
    public int MaxRetries { get; set; } = 3;
    public int PopTimeoutSeconds { get; set; } = 5;
    public int ProcessingTimeoutSeconds { get; set; } = 300;
}
