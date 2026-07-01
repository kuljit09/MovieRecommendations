using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MovieRecommender.Core.Entities;
using MovieRecommender.Infrastructure.Data;
using MovieRecommender.Infrastructure.Repositories;
using Xunit;

namespace MovieRecommender.Tests.Unit;

/// <summary>
/// Unit tests for MovieRepository using EF Core InMemory provider.
/// Note: InMemory provider does NOT support SQL LIKE queries, so we test
/// what the repository guarantees, not the SQL translation.
/// For full SQLite behavior, use Integration tests.
/// </summary>
public class MovieRepositoryTests : IDisposable
{
    private readonly MovieDbContext _db;
    private readonly MovieRepository _repo;

    public MovieRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<MovieDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db = new MovieDbContext(options);
        _repo = new MovieRepository(_db);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingMovie_ReturnsMovie()
    {
        // Arrange
        var movie = new Movie
        {
            Title = "Inception",
            Genre = "Sci-Fi,Thriller",
            Director = "Christopher Nolan",
            Cast = "Leonardo DiCaprio",
            Description = "A dream within a dream.",
            ReleaseYear = 2010,
            ImdbRating = 8.8
        };
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();

        // Act
        var result = await _repo.GetByIdAsync(movie.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("Inception");
        result.ImdbRating.Should().Be(8.8);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        // Act
        var result = await _repo.GetByIdAsync(9999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMoviesOrderedByRating()
    {
        // Arrange
        _db.Movies.AddRange(
            new Movie { Title = "Low Rated", ImdbRating = 5.0, Genre = "Drama", Description = "test", Director = "test", Cast = "test", ReleaseYear = 2020 },
            new Movie { Title = "High Rated", ImdbRating = 9.0, Genre = "Drama", Description = "test", Director = "test", Cast = "test", ReleaseYear = 2020 },
            new Movie { Title = "Mid Rated", ImdbRating = 7.0, Genre = "Drama", Description = "test", Director = "test", Cast = "test", ReleaseYear = 2020 }
        );
        await _db.SaveChangesAsync();

        // Act
        var results = (await _repo.GetAllAsync()).ToList();

        // Assert
        results.Should().HaveCount(3);
        results[0].Title.Should().Be("High Rated");
        results[1].Title.Should().Be("Mid Rated");
        results[2].Title.Should().Be("Low Rated");
    }

    [Fact]
    public async Task AddAsync_ValidMovie_PersistsAndReturnsWithId()
    {
        // Arrange
        var movie = new Movie
        {
            Title = "New Movie",
            Genre = "Action",
            Director = "Test Director",
            Cast = "Actor One",
            Description = "A test movie.",
            ReleaseYear = 2024,
            ImdbRating = 7.5
        };

        // Act
        var result = await _repo.AddAsync(movie);

        // Assert
        result.Id.Should().BeGreaterThan(0);
        result.Title.Should().Be("New Movie");

        var inDb = await _db.Movies.FindAsync(result.Id);
        inDb.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateEmbeddingIdAsync_SetsEmbeddingId()
    {
        // Arrange
        var movie = new Movie
        {
            Title = "Test", Genre = "Drama", Director = "Dir",
            Cast = "Act", Description = "Desc", ReleaseYear = 2020, ImdbRating = 7.0
        };
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();

        // Act
        await _repo.UpdateEmbeddingIdAsync(movie.Id, "movie_1");

        // Assert
        var updated = await _db.Movies.FindAsync(movie.Id);
        updated!.EmbeddingId.Should().Be("movie_1");
    }

    public void Dispose()
    {
        _db.Database.EnsureDeleted();
        _db.Dispose();
    }
}
