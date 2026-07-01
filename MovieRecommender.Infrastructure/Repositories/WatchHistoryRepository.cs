using Microsoft.EntityFrameworkCore;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;
using MovieRecommender.Infrastructure.Data;

namespace MovieRecommender.Infrastructure.Repositories;

public class WatchHistoryRepository : IWatchHistoryRepository
{
    private readonly MovieDbContext _db;

    public WatchHistoryRepository(MovieDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<WatchHistory>> GetByUserIdAsync(int userId)
        => await _db.WatchHistories
            .Include(wh => wh.Movie)
            .Include(wh => wh.User)
            .Where(wh => wh.UserId == userId)
            .OrderByDescending(wh => wh.WatchedAt)
            .ToListAsync();

    public async Task<WatchHistory> AddAsync(WatchHistory history)
    {
        _db.WatchHistories.Add(history);
        await _db.SaveChangesAsync();
        // Re-load with navigation properties
        return await _db.WatchHistories
            .Include(wh => wh.Movie)
            .Include(wh => wh.User)
            .FirstAsync(wh => wh.Id == history.Id);
    }

    public async Task<IEnumerable<Movie>> GetWatchedMoviesAsync(int userId)
        => await _db.WatchHistories
            .Where(wh => wh.UserId == userId)
            .Include(wh => wh.Movie)
            .Select(wh => wh.Movie)
            .Distinct()
            .ToListAsync();

    public async Task<bool> HasWatchedAsync(int userId, int movieId)
        => await _db.WatchHistories
            .AnyAsync(wh => wh.UserId == userId && wh.MovieId == movieId);
}

public class UserRepository : IUserRepository
{
    private readonly MovieDbContext _db;

    public UserRepository(MovieDbContext db)
    {
        _db = db;
    }

    public async Task<User?> GetByIdAsync(int id)
        => await _db.Users.FindAsync(id);

    public async Task<IEnumerable<User>> GetAllAsync()
        => await _db.Users.ToListAsync();

    public async Task<User> AddAsync(User user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }
}
