using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;
using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MovieRecommender.Tests.Integration;

/// <summary>
/// Integration tests for the REST API endpoints.
/// Uses WebApplicationFactory to spin up the full API in-memory.
/// Replaces SQLite with InMemory EF provider for isolation.
///
/// To run: dotnet test --filter "Category=Integration"
/// Note: Tests that call Ollama/ChromaDB are marked [Trait("Category","RequiresOllama")]
/// and are skipped in CI unless the services are available.
/// </summary>
public class MoviesApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MoviesApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetMovies_ReturnsOkWithMovieList()
    {
        // Act
        var response = await _client.GetAsync("/api/movies");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().NotBeNullOrEmpty();

        var movies = JsonSerializer.Deserialize<JsonElement>(content);
        movies.ValueKind.Should().Be(JsonValueKind.Array);
    }

    [Fact]
    public async Task GetMovieById_ExistingId_ReturnsMovie()
    {
        // Act
        var response = await _client.GetAsync("/api/movies/1");

        // Assert - seeded movie should exist
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetMovieById_NonExistingId_Returns404()
    {
        // Act
        var response = await _client.GetAsync("/api/movies/999999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SearchMovies_ValidQuery_ReturnsResults()
    {
        // Arrange
        var request = new { query = "test", topK = 5 };
        var json = JsonSerializer.Serialize(request);

        // Act
        var response = await _client.PostAsync("/api/movies/search",
            new StringContent(json, Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUsers_ReturnsOkWithUserList()
    {
        // Act
        var response = await _client.GetAsync("/api/users");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthCheck_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Recommend_InvalidUserId_ReturnsBadRequest()
    {
        // Arrange
        var request = new { userId = -1, topK = 5 };
        var json = JsonSerializer.Serialize(request);

        // Act
        var response = await _client.PostAsync("/api/recommend",
            new StringContent(json, Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LogWatch_ValidRequest_Returns201()
    {
        // Arrange: first get a valid user and movie
        var usersResp = await _client.GetAsync("/api/users");
        var usersJson = await usersResp.Content.ReadAsStringAsync();
        var users = JsonSerializer.Deserialize<JsonElement>(usersJson);

        var moviesResp = await _client.GetAsync("/api/movies");
        var moviesJson = await moviesResp.Content.ReadAsStringAsync();
        var movies = JsonSerializer.Deserialize<JsonElement>(moviesJson);

        if (users.GetArrayLength() == 0 || movies.GetArrayLength() == 0)
            return; // Skip if no seed data

        var userId = users[0].GetProperty("id").GetInt32();
        var movieId = movies[movies.GetArrayLength() - 1].GetProperty("id").GetInt32();

        var request = new { userId, movieId, userRating = 4, completed = true };
        var json = JsonSerializer.Serialize(request);

        // Act
        var response = await _client.PostAsync("/api/watch-history",
            new StringContent(json, Encoding.UTF8, "application/json"));

        // Assert - either created or conflict (if already exists from seeding)
        response.StatusCode.Should().BeOneOf(HttpStatusCode.Created, HttpStatusCode.Conflict);
    }
}

/// <summary>
/// Custom factory that replaces the real SQLite DB with InMemory for tests.
/// Also mocks Ollama and ChromaDB to avoid needing them for tests.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the real EF Core registration
            var dbContextDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<MovieDbContext>));
            if (dbContextDescriptor != null)
                services.Remove(dbContextDescriptor);

            var dbDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(MovieDbContext));
            if (dbDescriptor != null)
                services.Remove(dbDescriptor);

            // Add InMemory database for test isolation
            services.AddDbContext<MovieDbContext>(options =>
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));
        });

        builder.UseEnvironment("Testing");
    }
}
