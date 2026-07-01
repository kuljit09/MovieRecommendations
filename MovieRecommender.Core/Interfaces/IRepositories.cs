using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Entities;

namespace MovieRecommender.Core.Interfaces;

// ---- Repository Interfaces (follow Repository Pattern) ----

public interface IMovieRepository
{
    Task<Movie?> GetByIdAsync(int id);
    Task<IEnumerable<Movie>> GetAllAsync();
    Task<IEnumerable<Movie>> SearchByTitleAsync(string title);
    Task<IEnumerable<Movie>> GetByGenreAsync(string genre);
    Task<Movie> AddAsync(Movie movie);
    Task UpdateEmbeddingIdAsync(int movieId, string embeddingId);
}

public interface IWatchHistoryRepository
{
    Task<IEnumerable<WatchHistory>> GetByUserIdAsync(int userId);
    Task<WatchHistory> AddAsync(WatchHistory history);
    Task<IEnumerable<Movie>> GetWatchedMoviesAsync(int userId);
    Task<bool> HasWatchedAsync(int userId, int movieId);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<IEnumerable<User>> GetAllAsync();
    Task<User> AddAsync(User user);
}

// ---- Service Interfaces ----

public interface IEmbeddingService
{
    /// <summary>
    /// Generate an embedding vector for a text using Ollama nomic-embed-text.
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text);
}

public interface IVectorStoreService
{
    /// <summary>
    /// Upsert a movie document with its embedding into ChromaDB.
    /// </summary>
    Task UpsertMovieAsync(Movie movie, float[] embedding);

    /// <summary>
    /// Find top-K similar movies by semantic similarity.
    /// Excludes movies the user has already watched.
    /// </summary>
    Task<List<(string EmbeddingId, double Score)>> SearchSimilarAsync(
        float[] queryEmbedding,
        int topK,
        IEnumerable<string> excludeIds);

    Task InitializeCollectionAsync();
}

public interface IRagService
{
    /// <summary>
    /// Full RAG pipeline: build context from watch history → semantic search → generate LLM recommendation.
    /// </summary>
    Task<RecommendationResponse> GetRecommendationsAsync(RecommendationRequest request);

    /// <summary>
    /// Conversational chat with movie context injected.
    /// </summary>
    Task<ChatResponse> ChatAsync(ChatRequest request);
}

public interface IMcpToolService
{
    Task<string> GetWatchHistorySummaryAsync(int userId);
    Task<string> GetMovieDetailsAsync(int movieId);
    Task<string> SearchMoviesAsync(string query);
    Task<string> GetTopRatedMoviesAsync(int topK = 5);
}
