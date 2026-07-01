using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.Infrastructure.Services;

/// <summary>
/// The core RAG (Retrieval-Augmented Generation) pipeline.
///
/// Flow:
///   1. Fetch user's watch history from SQLite
///   2. Build a semantic query from watched movies
///   3. Generate embedding via Ollama (nomic-embed-text)
///   4. Search ChromaDB for similar movies (Vector Search)
///   5. Build a rich prompt with retrieved context
///   6. Call Ollama LLM (llama3.2) to generate natural language recommendations
///   7. Parse and return structured recommendations
/// </summary>
public class RagService : IRagService
{
    private readonly IWatchHistoryRepository _watchHistoryRepo;
    private readonly IMovieRepository _movieRepo;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStoreService _vectorStore;
    private readonly ILogger<RagService> _logger;
    private readonly HttpClient _http;
    private readonly string _ollamaBaseUrl;
    private readonly string _llmModel;

    public RagService(
        IWatchHistoryRepository watchHistoryRepo,
        IMovieRepository movieRepo,
        IEmbeddingService embeddingService,
        IVectorStoreService vectorStore,
        ILogger<RagService> logger,
        HttpClient http,
        IConfiguration config)
    {
        _watchHistoryRepo = watchHistoryRepo;
        _movieRepo = movieRepo;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _logger = logger;
        _http = http;
        _ollamaBaseUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
        _llmModel = config["Ollama:LlmModel"] ?? "llama3.2";
    }

    public async Task<RecommendationResponse> GetRecommendationsAsync(RecommendationRequest request)
    {
        // Step 1: Fetch watch history
        var watchedMovies = (await _watchHistoryRepo.GetWatchedMoviesAsync(request.UserId)).ToList();

        if (!watchedMovies.Any())
        {
            return new RecommendationResponse(
                new List<RecommendedMovie>(),
                "No watch history found. Please add some movies to your watch history first.",
                "No context available."
            );
        }

        // Step 2: Build semantic query from watch history
        var semanticQuery = BuildSemanticQuery(watchedMovies, request.AdditionalPreference);
        _logger.LogInformation("Semantic query built: {Query}", semanticQuery);

        // Step 3: Generate embedding for the query
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(semanticQuery);

        // Step 4: Find similar movies in vector store, exclude already watched
        var watchedEmbeddingIds = watchedMovies
            .Where(m => m.EmbeddingId != null)
            .Select(m => m.EmbeddingId!)
            .ToList();

        var similarResults = await _vectorStore.SearchSimilarAsync(
            queryEmbedding,
            request.TopK + 5,   // fetch extra for filtering
            watchedEmbeddingIds
        );

        if (!similarResults.Any())
        {
            return new RecommendationResponse(
                new List<RecommendedMovie>(),
                "No similar movies found in the vector store. Try seeding more movies.",
                semanticQuery
            );
        }

        // Step 5: Load movie details for retrieved results
        var retrievedMovies = new List<(Movie Movie, double Score)>();
        foreach (var (embeddingId, score) in similarResults.Take(request.TopK + 5))
        {
            // EmbeddingId format: "movie_{id}"
            if (int.TryParse(embeddingId.Replace("movie_", ""), out int movieId))
            {
                var movie = await _movieRepo.GetByIdAsync(movieId);
                if (movie != null && !watchedMovies.Any(w => w.Id == movie.Id))
                    retrievedMovies.Add((movie, score));
            }
        }
        retrievedMovies = retrievedMovies.Take(request.TopK).ToList();

        // Step 6: Build RAG prompt with retrieved context
        var (prompt, contextSummary) = BuildRecommendationPrompt(
            watchedMovies, retrievedMovies, request.AdditionalPreference);

        // Step 7: Call Ollama LLM for explanation
        var llmResponse = await CallOllamaAsync(prompt);

        // Step 8: Build structured response
        var recommendations = retrievedMovies.Select(r => new RecommendedMovie(
            r.Movie.Id,
            r.Movie.Title,
            r.Movie.Genre,
            r.Movie.ImdbRating,
            Math.Round(r.Score, 3),
            ExtractReasonFromLlmResponse(llmResponse, r.Movie.Title)
        )).ToList();

        return new RecommendationResponse(recommendations, llmResponse, contextSummary);
    }

    public async Task<ChatResponse> ChatAsync(ChatRequest request)
    {
        // Inject user's watch context into the chat
        var watchedMovies = (await _watchHistoryRepo.GetWatchedMoviesAsync(request.UserId)).ToList();
        var contextSummary = watchedMovies.Any()
            ? $"User has watched: {string.Join(", ", watchedMovies.Take(5).Select(m => m.Title))}"
            : "User has no watch history.";

        // Semantic search based on the chat message
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Message);
        var similarResults = await _vectorStore.SearchSimilarAsync(queryEmbedding, 3,
            watchedMovies.Where(m => m.EmbeddingId != null).Select(m => m.EmbeddingId!));

        var contextMovies = new List<string>();
        foreach (var (embeddingId, _) in similarResults)
        {
            if (int.TryParse(embeddingId.Replace("movie_", ""), out int movieId))
            {
                var movie = await _movieRepo.GetByIdAsync(movieId);
                if (movie != null)
                    contextMovies.Add($"- {movie.Title} ({movie.Genre}, {movie.ReleaseYear}): {movie.Description}");
            }
        }

        var prompt = $"""
            You are an expert movie recommendation assistant. Use the following context to answer the user's question.

            User watch history context: {contextSummary}

            Related movies from our database:
            {string.Join("\n", contextMovies)}

            User question: {request.Message}

            Provide a helpful, conversational response based on the context above.
            """;

        var reply = await CallOllamaAsync(prompt);
        return new ChatResponse(reply, contextSummary);
    }

    // ---------- Private helpers ----------

    private static string BuildSemanticQuery(
        List<Movie> watchedMovies,
        string? additionalPreference)
    {
        // Build a rich semantic query from the user's taste profile
        var genres = watchedMovies
            .SelectMany(m => m.Genre.Split(','))
            .GroupBy(g => g.Trim())
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => g.Key);

        var topRated = watchedMovies
            .Where(m => m.ImdbRating > 7.5)
            .Take(3)
            .Select(m => m.Title);

        var descriptions = watchedMovies
            .Take(5)
            .Select(m => m.Description.Length > 100 ? m.Description[..100] : m.Description);

        var sb = new StringBuilder();
        sb.Append($"Movies similar to: {string.Join(", ", watchedMovies.Take(5).Select(m => m.Title))}. ");
        sb.Append($"Preferred genres: {string.Join(", ", genres)}. ");
        if (topRated.Any())
            sb.Append($"Enjoyed highly rated: {string.Join(", ", topRated)}. ");
        sb.Append($"Themes: {string.Join(" ", descriptions)}");
        if (!string.IsNullOrWhiteSpace(additionalPreference))
            sb.Append($" Additional preference: {additionalPreference}");

        return sb.ToString();
    }

    private static (string Prompt, string ContextSummary) BuildRecommendationPrompt(
        List<Movie> watchedMovies,
        List<(Movie Movie, double Score)> candidates,
        string? additionalPreference)
    {
        var watchedSummary = string.Join("\n", watchedMovies.Take(5).Select(m =>
            $"- {m.Title} ({m.Genre}, {m.ReleaseYear}) — Rating: {m.ImdbRating}"));

        var candidateSummary = string.Join("\n", candidates.Select(c =>
            $"- {c.Movie.Title} ({c.Movie.Genre}, {c.Movie.ReleaseYear}) — Rating: {c.Movie.ImdbRating}, " +
            $"Similarity: {c.Score:P0}. Description: {c.Movie.Description}"));

        var preference = additionalPreference is not null
            ? $"\nUser additional preference: {additionalPreference}" : "";

        var prompt = $"""
            You are an expert movie recommendation assistant. Based on the user's watch history and the candidate movies retrieved from a semantic search, provide a brief explanation of why these movies are recommended.

            USER'S WATCH HISTORY:
            {watchedSummary}

            RETRIEVED CANDIDATE MOVIES (ranked by semantic similarity):
            {candidateSummary}
            {preference}

            For each candidate movie, write ONE short sentence explaining why it suits this user's taste. 
            Format: "MovieTitle: reason"
            Be specific about the genre connection, thematic similarity, or director/actor overlap.
            Keep it conversational and encouraging.
            """;

        return (prompt, $"Watch history: {watchedSummary}\n\nCandidates: {candidateSummary}");
    }

    private async Task<string> CallOllamaAsync(string prompt)
    {
        var requestBody = new
        {
            model = _llmModel,
            prompt,
            stream = false,
            options = new { temperature = 0.7, top_p = 0.9, num_predict = 800 }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogDebug("Calling Ollama LLM model={Model}", _llmModel);
        var response = await _http.PostAsync($"{_ollamaBaseUrl}/api/generate", content);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<OllamaGenerateResponse>(body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return result?.Response?.Trim() ?? "No response from LLM.";
    }

    private static string ExtractReasonFromLlmResponse(string llmResponse, string movieTitle)
    {
        // Try to find the line that mentions this movie title
        var lines = llmResponse.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var matchingLine = lines.FirstOrDefault(l =>
            l.Contains(movieTitle, StringComparison.OrdinalIgnoreCase));

        if (matchingLine is not null)
        {
            var colonIndex = matchingLine.IndexOf(':');
            return colonIndex >= 0
                ? matchingLine[(colonIndex + 1)..].Trim()
                : matchingLine.Trim();
        }

        return "Recommended based on your viewing preferences and semantic similarity.";
    }

    private record OllamaGenerateResponse(string Response, bool Done);
}
