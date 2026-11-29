namespace PlexAutoplay.Domain.Entities;

/// <summary>Filme sincronizado do catálogo Plex.</summary>
public class Movie
{
    public string RatingKey { get; set; } = string.Empty;
    public string LibraryRatingKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Thumb { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public string Genre { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}