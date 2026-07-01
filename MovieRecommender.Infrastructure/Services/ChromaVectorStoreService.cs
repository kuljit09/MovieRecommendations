using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.Infrastructure.Services;

/// <summary>
/// Manages a ChromaDB collection for movie embeddings.
/// ChromaDB runs locally via Docker: docker run -p 8000:8000 chromadb/chroma
/// Uses ChromaDB's REST API (v1).
/// </summary>
public class ChromaVectorStoreService : IVectorStoreService
{
    private readonly HttpClient _http;
    private readonly ILogger<ChromaVectorStoreService> _logger;
    private readonly string _baseUrl;
    private readonly string _collectionName;
    private string? _collectionId;

    public ChromaVectorStoreService(
        HttpClient http,
        ILogger<ChromaVectorStoreService> logger,
        IConfiguration config)
    {
        _http = http;
        _logger = logger;
        _baseUrl = config["Chroma:BaseUrl"] ?? "http://localhost:8000";
        _collectionName = config["Chroma:CollectionName"] ?? "movies";
    }

    public async Task InitializeCollectionAsync()
    {
        try
        {
            // Try to get existing collection
            var getResp = await _http.GetAsync($"{_baseUrl}/api/v1/collections/{_collectionName}");
            if (getResp.IsSuccessStatusCode)
            {
                var body = await getResp.Content.ReadAsStringAsync();
                var col = JsonSerializer.Deserialize<ChromaCollection>(body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                _collectionId = col?.Id;
                _logger.LogInformation("Connected to existing ChromaDB collection '{Name}' id={Id}", _collectionName, _collectionId);
                return;
            }

            // Create new collection with cosine similarity
            var createPayload = new
            {
                name = _collectionName,
                metadata = new { @"hnsw:space" = "cosine" }
            };
            var json = JsonSerializer.Serialize(createPayload);
            var createResp = await _http.PostAsync(
                $"{_baseUrl}/api/v1/collections",
                new StringContent(json, Encoding.UTF8, "application/json"));
            createResp.EnsureSuccessStatusCode();

            var createBody = await createResp.Content.ReadAsStringAsync();
            var newCol = JsonSerializer.Deserialize<ChromaCollection>(createBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _collectionId = newCol?.Id;
            _logger.LogInformation("Created ChromaDB collection '{Name}' id={Id}", _collectionName, _collectionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize ChromaDB. Is ChromaDB running at {Url}?", _baseUrl);
            throw;
        }
    }

    public async Task UpsertMovieAsync(Movie movie, float[] embedding)
    {
        await EnsureCollectionAsync();

        var embeddingId = $"movie_{movie.Id}";

        // ChromaDB upsert: add or update
        var payload = new
        {
            ids = new[] { embeddingId },
            embeddings = new[] { embedding },
            documents = new[] { BuildMovieDocument(movie) },
            metadatas = new[]
            {
                new
                {
                    movie_id = movie.Id.ToString(),
                    title = movie.Title,
                    genre = movie.Genre,
                    year = movie.ReleaseYear.ToString(),
                    rating = movie.ImdbRating.ToString("F1")
                }
            }
        };

        var json = JsonSerializer.Serialize(payload);
        var resp = await _http.PostAsync(
            $"{_baseUrl}/api/v1/collections/{_collectionId}/upsert",
            new StringContent(json, Encoding.UTF8, "application/json"));
        resp.EnsureSuccessStatusCode();

        _logger.LogDebug("Upserted movie '{Title}' (id={EmbeddingId}) into ChromaDB", movie.Title, embeddingId);
    }

    public async Task<List<(string EmbeddingId, double Score)>> SearchSimilarAsync(
        float[] queryEmbedding,
        int topK,
        IEnumerable<string> excludeIds)
    {
        await EnsureCollectionAsync();

        // Request more results so we can filter excluded ones
        var requestCount = topK + excludeIds.Count() + 5;

        var payload = new
        {
            query_embeddings = new[] { queryEmbedding },
            n_results = requestCount,
            include = new[] { "distances", "metadatas", "documents" }
        };

        var json = JsonSerializer.Serialize(payload);
        var resp = await _http.PostAsync(
            $"{_baseUrl}/api/v1/collections/{_collectionId}/query",
            new StringContent(json, Encoding.UTF8, "application/json"));
        resp.EnsureSuccessStatusCode();

        var body = await resp.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ChromaQueryResult>(body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (result?.Ids is null || result.Ids.Count == 0)
            return new List<(string, double)>();

        var excludeSet = excludeIds.ToHashSet();
        var results = new List<(string EmbeddingId, double Score)>();

        var ids = result.Ids[0];
        // ChromaDB returns "distance" for cosine: distance = 1 - similarity
        // Convert: similarity = 1 - distance
        var distances = result.Distances?[0] ?? new List<double>();

        for (int i = 0; i < ids.Count && results.Count < topK; i++)
        {
            if (!excludeSet.Contains(ids[i]))
            {
                var similarity = distances.Count > i ? 1.0 - distances[i] : 0.0;
                results.Add((ids[i], similarity));
            }
        }

        return results;
    }

    private async Task EnsureCollectionAsync()
    {
        if (_collectionId is null)
            await InitializeCollectionAsync();
    }

    private static string BuildMovieDocument(Movie movie)
        => $"Title: {movie.Title}. Genre: {movie.Genre}. Director: {movie.Director}. " +
           $"Cast: {movie.Cast}. Year: {movie.ReleaseYear}. Rating: {movie.ImdbRating}. " +
           $"Description: {movie.Description}";

    // ChromaDB response models
    private record ChromaCollection(string Id, string Name);

    private record ChromaQueryResult(
        List<List<string>> Ids,
        List<List<double>>? Distances,
        List<List<Dictionary<string, string>>>? Metadatas,
        List<List<string>>? Documents
    );
}
