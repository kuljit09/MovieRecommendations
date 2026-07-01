using ModelContextProtocol.Server;
using System.ComponentModel;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.McpServer.Tools;

/// <summary>
/// MCP Tools for Movie Recommendations.
/// These tools are registered with the MCP SDK and exposed over the Model Context Protocol.
/// An LLM (or any MCP client) can call these tools to interact with the movie system.
///
/// MCP Concept:
/// - Tools are functions the AI can call to take actions (side effects).
/// - Resources are read-only data the AI can retrieve.
/// - The MCP SDK auto-generates the tool schema from parameter types + XML docs.
/// </summary>
[McpServerToolType]
public class MovieRecommendationTools
{
    private readonly IMovieRepository _movieRepo;
    private readonly IWatchHistoryRepository _watchHistoryRepo;
    private readonly IUserRepository _userRepo;

    public MovieRecommendationTools(
        IMovieRepository movieRepo,
        IWatchHistoryRepository watchHistoryRepo,
        IUserRepository userRepo)
    {
        _movieRepo = movieRepo;
        _watchHistoryRepo = watchHistoryRepo;
        _userRepo = userRepo;
    }

    [McpServerTool, Description("Search for movies by title or keyword. Returns matching movies with details.")]
    public async Task<string> SearchMovies(
        [Description("The title or keyword to search for")] string query)
    {
        var movies = await _movieRepo.SearchByTitleAsync(query);
        if (!movies.Any())
            return $"No movies found matching '{query}'.";

        var lines = movies.Take(10).Select(m =>
            $"[ID:{m.Id}] {m.Title} ({m.ReleaseYear}) | Genre: {m.Genre} | Rating: {m.ImdbRating}/10 | Director: {m.Director}");

        return $"Found {movies.Count()} movie(s) for '{query}':\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Get detailed information about a specific movie by its ID.")]
    public async Task<string> GetMovieDetails(
        [Description("The unique ID of the movie")] int movieId)
    {
        var movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie is null)
            return $"Movie with ID {movieId} not found.";

        return $"""
            Title: {movie.Title}
            Year: {movie.ReleaseYear}
            Genre: {movie.Genre}
            Director: {movie.Director}
            Cast: {movie.Cast}
            IMDB Rating: {movie.ImdbRating}/10
            Language: {movie.Language}
            Description: {movie.Description}
            """;
    }

    [McpServerTool, Description("Get the watch history summary for a user. Shows recently watched movies and preferences.")]
    public async Task<string> GetUserWatchHistory(
        [Description("The user ID to retrieve history for")] int userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user is null)
            return $"User with ID {userId} not found.";

        var history = (await _watchHistoryRepo.GetByUserIdAsync(userId)).ToList();
        if (!history.Any())
            return $"User '{user.Name}' has no watch history yet.";

        var lines = history.Take(10).Select(h =>
            $"- {h.Movie.Title} | Watched: {h.WatchedAt:yyyy-MM-dd} | Rating: {h.UserRating}/5 stars");

        var avgRating = history.Where(h => h.UserRating > 0).Average(h => (double?)h.UserRating) ?? 0;
        var genres = history
            .SelectMany(h => h.Movie.Genre.Split(','))
            .GroupBy(g => g.Trim())
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => g.Key);

        return $"""
            User: {user.Name} ({user.Email})
            Total watched: {history.Count} movies
            Average rating given: {avgRating:F1}/5
            Favourite genres: {string.Join(", ", genres)}

            Recent watch history:
            {string.Join("\n", lines)}
            """;
    }

    [McpServerTool, Description("Get the top-rated movies from the database.")]
    public async Task<string> GetTopRatedMovies(
        [Description("Number of top movies to return (default 5, max 20)")] int count = 5)
    {
        count = Math.Clamp(count, 1, 20);
        var movies = (await _movieRepo.GetAllAsync()).Take(count);

        var lines = movies.Select((m, i) =>
            $"{i + 1}. {m.Title} ({m.ReleaseYear}) — {m.ImdbRating}/10 | {m.Genre}");

        return $"Top {count} rated movies:\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Get movies filtered by genre. Supports genres like Action, Sci-Fi, Drama, Thriller, etc.")]
    public async Task<string> GetMoviesByGenre(
        [Description("The genre to filter by (e.g., Action, Sci-Fi, Drama)")] string genre)
    {
        var movies = await _movieRepo.GetByGenreAsync(genre);
        if (!movies.Any())
            return $"No movies found in genre '{genre}'.";

        var lines = movies.Take(10).Select(m =>
            $"[ID:{m.Id}] {m.Title} ({m.ReleaseYear}) — {m.ImdbRating}/10");

        return $"Movies in genre '{genre}':\n" + string.Join("\n", lines);
    }

    [McpServerTool, Description("Log that a user has watched a movie. Records it in their watch history.")]
    public async Task<string> LogWatchedMovie(
        [Description("The user ID")] int userId,
        [Description("The movie ID")] int movieId,
        [Description("User's rating from 1-5 (0 if not rated)")] int rating = 0)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user is null) return $"User {userId} not found.";

        var movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie is null) return $"Movie {movieId} not found.";

        var alreadyWatched = await _watchHistoryRepo.HasWatchedAsync(userId, movieId);
        if (alreadyWatched)
            return $"'{movie.Title}' is already in {user.Name}'s watch history.";

        await _watchHistoryRepo.AddAsync(new Core.Entities.WatchHistory
        {
            UserId = userId,
            MovieId = movieId,
            UserRating = Math.Clamp(rating, 0, 5),
            WatchedAt = DateTime.UtcNow
        });

        return $"Successfully logged that {user.Name} watched '{movie.Title}'" +
               (rating > 0 ? $" and rated it {rating}/5 stars." : ".");
    }

    [McpServerTool, Description("List all available users in the system.")]
    public async Task<string> ListUsers()
    {
        var users = await _userRepo.GetAllAsync();
        if (!users.Any()) return "No users found.";

        var lines = users.Select(u => $"[ID:{u.Id}] {u.Name} ({u.Email})");
        return "Users:\n" + string.Join("\n", lines);
    }
}
