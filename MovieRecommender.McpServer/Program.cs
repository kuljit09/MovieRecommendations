using Microsoft.EntityFrameworkCore;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;
using MovieRecommender.Infrastructure.Embeddings;
using MovieRecommender.Infrastructure.Repositories;
using MovieRecommender.Infrastructure.Services;
using MovieRecommender.McpServer.Tools;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// ---------------------------------------------------------------
// Database (SQLite shared with the API)
// ---------------------------------------------------------------
builder.Services.AddDbContext<MovieDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=../MovieRecommender.Api/movies.db"));

// ---------------------------------------------------------------
// Repositories
// ---------------------------------------------------------------
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IWatchHistoryRepository, WatchHistoryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// ---------------------------------------------------------------
// Embedding & Vector Store Services
// ---------------------------------------------------------------
builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>();
builder.Services.AddHttpClient<IVectorStoreService, ChromaVectorStoreService>();

// ---------------------------------------------------------------
// MCP Server Registration
// The MCP SDK registers tools from the assembly and exposes them
// over the Model Context Protocol (JSON-RPC over HTTP SSE or stdio).
// ---------------------------------------------------------------
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly(typeof(MovieRecommendationTools).Assembly);

// Register tool classes for DI
builder.Services.AddTransient<MovieRecommendationTools>();

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// ---------------------------------------------------------------
// Map MCP endpoint
// ---------------------------------------------------------------
app.MapMcp("/mcp");

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Service = "MCP Server", Time = DateTime.UtcNow }));

// List registered tools (for debugging)
app.MapGet("/tools", () => Results.Ok(new
{
    Tools = new[]
    {
        "SearchMovies", "GetMovieDetails", "GetUserWatchHistory",
        "GetTopRatedMovies", "GetMoviesByGenre", "LogWatchedMovie", "ListUsers"
    }
}));

app.Logger.LogInformation("MCP Server starting on {Urls}", string.Join(", ", app.Urls));
await app.RunAsync();
