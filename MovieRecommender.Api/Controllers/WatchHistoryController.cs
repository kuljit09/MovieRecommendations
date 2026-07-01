using Microsoft.AspNetCore.Mvc;
using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.Api.Controllers;

/// <summary>
/// Manage user watch history.
/// </summary>
[ApiController]
[Route("api/watch-history")]
[Produces("application/json")]
public class WatchHistoryController : ControllerBase
{
    private readonly IWatchHistoryRepository _historyRepo;
    private readonly IMovieRepository _movieRepo;
    private readonly IUserRepository _userRepo;

    public WatchHistoryController(
        IWatchHistoryRepository historyRepo,
        IMovieRepository movieRepo,
        IUserRepository userRepo)
    {
        _historyRepo = historyRepo;
        _movieRepo = movieRepo;
        _userRepo = userRepo;
    }

    /// <summary>Get all watched movies for a user.</summary>
    [HttpGet("{userId:int}")]
    [ProducesResponseType(typeof(IEnumerable<WatchHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByUser(int userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user is null) return NotFound($"User {userId} not found.");

        var history = await _historyRepo.GetByUserIdAsync(userId);
        var dtos = history.Select(h => new WatchHistoryDto(
            h.Id, h.UserId, h.User.Name, h.MovieId, h.Movie.Title,
            h.WatchedAt, h.UserRating, h.Completed));

        return Ok(dtos);
    }

    /// <summary>Log that a user has watched a movie.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(WatchHistoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LogWatch([FromBody] WatchHistoryRequest request)
    {
        var user = await _userRepo.GetByIdAsync(request.UserId);
        if (user is null) return NotFound($"User {request.UserId} not found.");

        var movie = await _movieRepo.GetByIdAsync(request.MovieId);
        if (movie is null) return NotFound($"Movie {request.MovieId} not found.");

        var alreadyWatched = await _historyRepo.HasWatchedAsync(request.UserId, request.MovieId);
        if (alreadyWatched)
            return Conflict($"'{movie.Title}' is already in {user.Name}'s watch history.");

        var entry = await _historyRepo.AddAsync(new WatchHistory
        {
            UserId = request.UserId,
            MovieId = request.MovieId,
            UserRating = Math.Clamp(request.UserRating, 0, 5),
            Completed = request.Completed,
            WatchedAt = DateTime.UtcNow
        });

        var dto = new WatchHistoryDto(
            entry.Id, entry.UserId, entry.User.Name,
            entry.MovieId, entry.Movie.Title,
            entry.WatchedAt, entry.UserRating, entry.Completed);

        return CreatedAtAction(nameof(GetByUser), new { userId = request.UserId }, dto);
    }
}

/// <summary>
/// User management.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepo;

    public UsersController(IUserRepository userRepo)
    {
        _userRepo = userRepo;
    }

    /// <summary>List all users.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _userRepo.GetAllAsync();
        return Ok(users.Select(u => new { u.Id, u.Name, u.Email, u.CreatedAt }));
    }

    /// <summary>Get a user by ID.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _userRepo.GetByIdAsync(id);
        return user is null
            ? NotFound($"User {id} not found.")
            : Ok(new { user.Id, user.Name, user.Email, user.CreatedAt });
    }

    /// <summary>Create a new user.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email))
            return BadRequest("Name and Email are required.");

        var user = await _userRepo.AddAsync(new User
        {
            Name = request.Name,
            Email = request.Email
        });
        return CreatedAtAction(nameof(GetById), new { id = user.Id },
            new { user.Id, user.Name, user.Email, user.CreatedAt });
    }
}

public record CreateUserRequest(string Name, string Email);
