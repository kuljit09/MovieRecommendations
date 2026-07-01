namespace MovieRecommender.Core.Entities;

public class WatchHistory
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int MovieId { get; set; }
    public DateTime WatchedAt { get; set; } = DateTime.UtcNow;
    public int UserRating { get; set; }   // 1-5 stars; 0 = not rated
    public bool Completed { get; set; } = true;

    // Navigation
    public User User { get; set; } = null!;
    public Movie Movie { get; set; } = null!;
}
