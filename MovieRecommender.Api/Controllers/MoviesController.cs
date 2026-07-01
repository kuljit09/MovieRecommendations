using Microsoft.AspNetCore.Mvc;
using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Entities;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.Api.Controllers;

/// <summary>
/// CRUD and search operations for movies.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class MoviesController : ControllerBase
{
    private readonly IMovieRepository _movieRepo;
    private readonly ILogger<MoviesController> _logger;

    public MoviesController(IMovieRepository movieRepo, ILogger<MoviesController> logger)
    {
        _movieRepo = movieRepo;
        _logger = logger;
    }

    /// <summary>Returns all movies ordered by IMDB rating descending.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MovieDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var movies = await _movieRepo.GetAllAsync();
        return Ok(movies.Select(ToDto));
    }

    /// <summary>Returns a single movie by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MovieDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var movie = await _movieRepo.GetByIdAsync(id);
        return movie is null ? NotFound($"Movie {id} not found.") : Ok(ToDto(movie));
    }

    /// <summary>
    /// Search movies by title. Supports partial matching.
    /// Example: POST /api/movies/search { "query": "inception" }
    /// </summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(IEnumerable<MovieDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromBody] MovieSearchRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            return BadRequest("Search query cannot be empty.");

        var movies = await _movieRepo.SearchByTitleAsync(request.Query);
        return Ok(movies.Take(request.TopK).Select(ToDto));
    }

    /// <summary>Get movies filtered by genre (partial match).</summary>
    [HttpGet("genre/{genre}")]
    [ProducesResponseType(typeof(IEnumerable<MovieDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByGenre(string genre)
    {
        var movies = await _movieRepo.GetByGenreAsync(genre);
        return Ok(movies.Select(ToDto));
    }

    private static MovieDto ToDto(Movie m) => new(
        m.Id, m.Title, m.Description, m.Genre,
        m.Director, m.Cast, m.ReleaseYear, m.ImdbRating,
        m.Language, m.PosterUrl);
}
