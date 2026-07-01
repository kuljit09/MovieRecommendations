using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;
using MovieRecommender.Infrastructure.Embeddings;
using MovieRecommender.Infrastructure.Repositories;
using MovieRecommender.Infrastructure.Seeding;
using MovieRecommender.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// ---------------------------------------------------------------
// Database — SQLite via EF Core 8
// ---------------------------------------------------------------
builder.Services.AddDbContext<MovieDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=movies.db",
        b => b.MigrationsAssembly("MovieRecommender.Infrastructure")));

// ---------------------------------------------------------------
// Repository Pattern — Scoped lifetime (per HTTP request)
// ---------------------------------------------------------------
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IWatchHistoryRepository, WatchHistoryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// ---------------------------------------------------------------
// GenAI Services
// HTTP clients registered for Ollama and ChromaDB
// ---------------------------------------------------------------
builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(120); // embedding can take time on first load
});

builder.Services.AddHttpClient<IVectorStoreService, ChromaVectorStoreService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient<IRagService, RagService>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(3); // LLM generation can be slow locally
});

// ---------------------------------------------------------------
// Seeders (transient — run once at startup)
// ---------------------------------------------------------------
builder.Services.AddTransient<DatabaseSeeder>();
builder.Services.AddTransient<EmbeddingSeeder>();

// ---------------------------------------------------------------
// CORS — Allow Angular dev server (port 4200)
// ---------------------------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins("http://localhost:4200", "http://localhost:4201")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ---------------------------------------------------------------
// Controllers + Swagger
// ---------------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Movie Recommender API",
        Version = "v1",
        Description = "GenAI-powered movie recommendation engine using RAG + Vector Search + MCP + Ollama. " +
                      "All services run locally — no cloud required.",
        Contact = new OpenApiContact { Name = "Movie Recommender", Email = "dev@localhost" }
    });
    // Include XML comments (optional — add GenerateDocumentationFile to csproj to enable)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);
});

// ---------------------------------------------------------------
// Build app
// ---------------------------------------------------------------
var app = builder.Build();

// ---------------------------------------------------------------
// Auto-seed database and embeddings on startup
// ---------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    try
    {
        var dbSeeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await dbSeeder.SeedAsync();

        // Seed embeddings only if Ollama and ChromaDB are available
        var skipEmbedding = builder.Configuration.GetValue<bool>("Seeding:SkipEmbeddingOnStartup");
        if (!skipEmbedding)
        {
            var embeddingSeeder = scope.ServiceProvider.GetRequiredService<EmbeddingSeeder>();
            await embeddingSeeder.SeedEmbeddingsAsync();
        }
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex,
            "Startup seeding failed. The API will still start — run /api/admin/seed-embeddings " +
            "manually once Ollama and ChromaDB are running.");
    }
}

// ---------------------------------------------------------------
// Middleware pipeline
// ---------------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Movie Recommender API v1");
        c.RoutePrefix = string.Empty; // Swagger at root URL
    });
}

app.UseCors("AllowAngular");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Health check
app.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Service = "Movie Recommender API",
    Time = DateTime.UtcNow,
    Endpoints = new[]
    {
        "GET /api/movies - List all movies",
        "GET /api/movies/{id} - Get movie by ID",
        "POST /api/movies/search - Search movies",
        "GET /api/users - List users",
        "GET /api/watch-history/{userId} - Get watch history",
        "POST /api/watch-history - Log watched movie",
        "POST /api/recommend - Get AI recommendations",
        "POST /api/chat - Chat with movie AI"
    }
}));

app.Logger.LogInformation("Movie Recommender API started. Swagger UI at http://localhost:5000");
await app.RunAsync();
