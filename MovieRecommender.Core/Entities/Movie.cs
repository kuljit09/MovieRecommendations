namespace MovieRecommender.Core.Entities;

public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;       // comma-separated e.g. "Action,Sci-Fi"
    public string Director { get; set; } = string.Empty;
    public string Cast { get; set; } = string.Empty;        // comma-separated lead actors
    public int ReleaseYear { get; set; }
    public double ImdbRating { get; set; }
    public string Language { get; set; } = "English";
    public string PosterUrl { get; set; } = string.Empty;

    // Vector embedding ID stored in ChromaDB - used to correlate back
    public string? EmbeddingId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<WatchHistory> WatchHistories { get; set; } = new List<WatchHistory>();
}
