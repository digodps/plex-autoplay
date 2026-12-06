namespace PlexAutoplay.Api.Configuration;

public class RedisOptions
{
    public string? ConnectionString { get; set; }
    public int QueueMaxSize { get; set; } = 5000;
}
