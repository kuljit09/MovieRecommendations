using Microsoft.EntityFrameworkCore;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;

namespace MovieRecommender.Infrastructure.Repositories;

public class MovieRepository : IMovieRepository
{
    private readonly MovieDbContext _db;

    public MovieRepository(MovieDbContext db)
    {
        _db = db;
    }

    public async Task<Movie?> GetByIdAsync(int id)
        => await _db.Movies.FindAsync(id);

    public async Task<IEnumerable<Movie>> GetAllAsync()
        => await _db.Movies.OrderByDescending(m => m.ImdbRating).ToListAsync();

    public async Task<IEnumerable<Movie>> SearchByTitleAsync(string title)
        => await _db.Movies
            .Where(m => EF.Functions.Like(m.Title, $"%{title}%"))
            .OrderByDescending(m => m.ImdbRating)
            .ToListAsync();

    public async Task<IEnumerable<Movie>> GetByGenreAsync(string genre)
        => await _db.Movies
            .Where(m => EF.Functions.Like(m.Genre, $"%{genre}%"))
            .OrderByDescending(m => m.ImdbRating)
            .ToListAsync();

    public async Task<Movie> AddAsync(Movie movie)
    {
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return movie;
    }

    public async Task UpdateEmbeddingIdAsync(int movieId, string embeddingId)
    {
        var movie = await _db.Movies.FindAsync(movieId);
        if (movie is not null)
        {
            movie.EmbeddingId = embeddingId;
            await _db.SaveChangesAsync();
        }
    }
}
