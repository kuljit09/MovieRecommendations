using FluentAssertions;
using Moq;
using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text.Json;
using Xunit;

namespace MovieRecommender.Tests.Unit;

/// <summary>
/// Unit tests for the RAG pipeline service.
/// Uses Moq to mock external dependencies (Ollama, ChromaDB).
/// Tests the orchestration logic without real network calls.
/// </summary>
public class RagServiceTests
{
    private readonly Mock<IWatchHistoryRepository> _watchHistoryRepoMock = new();
    private readonly Mock<IMovieRepository> _movieRepoMock = new();
    private readonly Mock<IEmbeddingService> _embeddingServiceMock = new();
    private readonly Mock<IVectorStoreService> _vectorStoreMock = new();
    private readonly Mock<ILogger<RagService>> _loggerMock = new();

    private RagService CreateService(HttpClient? httpClient = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ollama:BaseUrl"] = "http://localhost:11434",
                ["Ollama:LlmModel"] = "llama3.2"
            })
            .Build();

        // Use a mock handler that returns a canned Ollama response
        httpClient ??= CreateMockHttpClient("""{"response":"Inception is a great choice because it shares the mind-bending narrative with The Matrix.","done":true}""");

        return new RagService(
            _watchHistoryRepoMock.Object,
            _movieRepoMock.Object,
            _embeddingServiceMock.Object,
            _vectorStoreMock.Object,
            _loggerMock.Object,
            httpClient,
            config);
    }

    [Fact]
    public async Task GetRecommendationsAsync_NoWatchHistory_ReturnsEmptyWithMessage()
    {
        // Arrange
        _watchHistoryRepoMock
            .Setup(r => r.GetWatchedMoviesAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<Movie>());

        var service = CreateService();

        // Act
        var result = await service.GetRecommendationsAsync(new RecommendationRequest(1, 5));

        // Assert
        result.Recommendations.Should().BeEmpty();
        result.AiExplanation.Should().Contain("No watch history");
    }

    [Fact]
    public async Task GetRecommendationsAsync_WithWatchHistory_CallsEmbeddingService()
    {
        // Arrange
        var watchedMovies = new List<Movie>
        {
            new() { Id = 1, Title = "Inception", Genre = "Sci-Fi,Thriller",
                Description = "A dream heist.", Director = "Nolan", Cast = "DiCaprio",
                ReleaseYear = 2010, ImdbRating = 8.8, EmbeddingId = "movie_1" }
        };

        _watchHistoryRepoMock
            .Setup(r => r.GetWatchedMoviesAsync(1))
            .ReturnsAsync(watchedMovies);

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(It.IsAny<string>()))
            .ReturnsAsync(new float[] { 0.1f, 0.2f, 0.3f });

        _vectorStoreMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new List<(string, double)> { ("movie_2", 0.92) });

        var candidateMovie = new Movie
        {
            Id = 2, Title = "Interstellar", Genre = "Sci-Fi,Adventure",
            Description = "Space exploration.", Director = "Nolan", Cast = "McConaughey",
            ReleaseYear = 2014, ImdbRating = 8.7, EmbeddingId = "movie_2"
        };
        _movieRepoMock
            .Setup(r => r.GetByIdAsync(2))
            .ReturnsAsync(candidateMovie);

        var service = CreateService();

        // Act
        var result = await service.GetRecommendationsAsync(new RecommendationRequest(1, 5));

        // Assert
        _embeddingServiceMock.Verify(e => e.GenerateEmbeddingAsync(It.IsAny<string>()), Times.Once);
        _vectorStoreMock.Verify(v => v.SearchSimilarAsync(
            It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<IEnumerable<string>>()), Times.Once);

        result.Recommendations.Should().HaveCount(1);
        result.Recommendations[0].Title.Should().Be("Interstellar");
        result.Recommendations[0].SimilarityScore.Should().BeApproximately(0.92, 0.001);
    }

    [Fact]
    public async Task ChatAsync_CallsEmbeddingAndReturnsResponse()
    {
        // Arrange
        _watchHistoryRepoMock
            .Setup(r => r.GetWatchedMoviesAsync(1))
            .ReturnsAsync(new List<Movie>
            {
                new() { Id = 1, Title = "Inception", EmbeddingId = "movie_1",
                    Genre = "Sci-Fi", Description = "test", Director = "test",
                    Cast = "test", ReleaseYear = 2010, ImdbRating = 8.8 }
            });

        _embeddingServiceMock
            .Setup(e => e.GenerateEmbeddingAsync(It.IsAny<string>()))
            .ReturnsAsync(new float[] { 0.1f, 0.2f });

        _vectorStoreMock
            .Setup(v => v.SearchSimilarAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<IEnumerable<string>>()))
            .ReturnsAsync(new List<(string, double)>());

        var service = CreateService();

        // Act
        var result = await service.ChatAsync(new ChatRequest(1, "What should I watch next?"));

        // Assert
        result.Reply.Should().NotBeNullOrEmpty();
        result.ContextSummary.Should().Contain("Inception");
    }

    // ---- Helper: Create a mock HttpClient with a canned response ----
    private static HttpClient CreateMockHttpClient(string responseContent)
    {
        var handler = new MockHttpMessageHandler(responseContent);
        return new HttpClient(handler);
    }

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _response;
        public MockHttpMessageHandler(string response) => _response = response;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_response, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
