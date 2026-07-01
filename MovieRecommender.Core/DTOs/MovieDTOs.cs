namespace MovieRecommender.Core.DTOs;

// ---------- Movie DTOs ----------
public record MovieDto(
    int Id,
    string Title,
    string Description,
    string Genre,
    string Director,
    string Cast,
    int ReleaseYear,
    double ImdbRating,
    string Language,
    string PosterUrl
);

public record MovieSearchRequest(string Query, int TopK = 10);

// ---------- Watch History DTOs ----------
public record WatchHistoryRequest(int UserId, int MovieId, int UserRating = 0, bool Completed = true);

public record WatchHistoryDto(
    int Id,
    int UserId,
    string UserName,
    int MovieId,
    string MovieTitle,
    DateTime WatchedAt,
    int UserRating,
    bool Completed
);

// ---------- Recommendation DTOs ----------
public record RecommendationRequest(
    int UserId,
    int TopK = 5,
    string? AdditionalPreference = null   // e.g. "I prefer action movies"
);

public record RecommendationResponse(
    List<RecommendedMovie> Recommendations,
    string AiExplanation,
    string ContextUsed    // debug: what RAG context was fed to the LLM
);

public record RecommendedMovie(
    int MovieId,
    string Title,
    string Genre,
    double ImdbRating,
    double SimilarityScore,
    string ReasonWhyRecommended
);

// ---------- Chat DTOs ----------
public record ChatRequest(int UserId, string Message);
public record ChatResponse(string Reply, string? ContextSummary);
