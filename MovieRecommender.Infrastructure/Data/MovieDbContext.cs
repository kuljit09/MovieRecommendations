using Microsoft.EntityFrameworkCore;
using MovieRecommender.Core.Entities;

namespace MovieRecommender.Infrastructure.Data;

/// <summary>
/// EF Core DbContext using SQLite as the local database.
/// SQLite file is stored at ./movies.db in the running directory.
/// </summary>
public class MovieDbContext : DbContext
{
    public MovieDbContext(DbContextOptions<MovieDbContext> options) : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<User> Users => Set<User>();
    public DbSet<WatchHistory> WatchHistories => Set<WatchHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Movie configuration
        modelBuilder.Entity<Movie>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Title).IsRequired().HasMaxLength(300);
            entity.Property(m => m.Genre).HasMaxLength(200);
            entity.Property(m => m.Description).HasMaxLength(2000);
            entity.HasIndex(m => m.Title);
            entity.HasIndex(m => m.EmbeddingId).IsUnique().HasFilter("[EmbeddingId] IS NOT NULL");
        });

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        // WatchHistory configuration - join between User and Movie
        modelBuilder.Entity<WatchHistory>(entity =>
        {
            entity.HasKey(wh => wh.Id);
            entity.HasOne(wh => wh.User)
                  .WithMany(u => u.WatchHistories)
                  .HasForeignKey(wh => wh.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(wh => wh.Movie)
                  .WithMany(m => m.WatchHistories)
                  .HasForeignKey(wh => wh.MovieId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(wh => new { wh.UserId, wh.MovieId });
        });
    }
}
