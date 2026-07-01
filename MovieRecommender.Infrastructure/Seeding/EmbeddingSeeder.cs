using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;

namespace MovieRecommender.Infrastructure.Seeding;

/// <summary>
/// Seeds all movies from SQLite into ChromaDB with embeddings.
/// This runs after DatabaseSeeder. Safe to re-run (upsert).
/// Requires Ollama + nomic-embed-text to be running.
/// </summary>
public class EmbeddingSeeder
{
    private readonly MovieDbContext _db;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStoreService _vectorStore;
    private readonly ILogger<EmbeddingSeeder> _logger;

    public EmbeddingSeeder(
        MovieDbContext db,
        IEmbeddingService embeddingService,
        IVectorStoreService vectorStore,
        ILogger<EmbeddingSeeder> logger)
    {
        _db = db;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _logger = logger;
    }

    public async Task SeedEmbeddingsAsync()
    {
        await _vectorStore.InitializeCollectionAsync();

        var movies = await _db.Movies.ToListAsync();
        _logger.LogInformation("Starting embedding generation for {Count} movies...", movies.Count);

        int indexed = 0;
        int skipped = 0;

        foreach (var movie in movies)
        {
            try
            {
                // Build rich text document for embedding
                var document = $"""
                    Title: {movie.Title}
                    Genre: {movie.Genre}
                    Director: {movie.Director}
                    Cast: {movie.Cast}
                    Year: {movie.ReleaseYear}
                    IMDB Rating: {movie.ImdbRating}
                    Description: {movie.Description}
                    """;

                var embedding = await _embeddingService.GenerateEmbeddingAsync(document);
                await _vectorStore.UpsertMovieAsync(movie, embedding);

                // Update the EmbeddingId in SQLite
                var embeddingId = $"movie_{movie.Id}";
                await _db.Movies
                    .Where(m => m.Id == movie.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.EmbeddingId, embeddingId));

                indexed++;
                _logger.LogInformation("[{Indexed}/{Total}] Indexed: {Title}", indexed, movies.Count, movie.Title);

                // Small delay to avoid overwhelming Ollama
                await Task.Delay(200);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to index movie '{Title}'", movie.Title);
                skipped++;
            }
        }

        _logger.LogInformation(
            "Embedding seeding complete. Indexed={Indexed}, Skipped={Skipped}",
            indexed, skipped);
    }
}
