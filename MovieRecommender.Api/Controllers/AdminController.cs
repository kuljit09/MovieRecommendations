using Microsoft.AspNetCore.Mvc;
using MovieRecommender.Infrastructure.Seeding;

namespace MovieRecommender.Api.Controllers;

/// <summary>
/// Admin endpoints for managing data seeding and system status.
/// Useful during development to manually trigger operations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly EmbeddingSeeder _embeddingSeeder;
    private readonly ILogger<AdminController> _logger;

    public AdminController(EmbeddingSeeder embeddingSeeder, ILogger<AdminController> logger)
    {
        _embeddingSeeder = embeddingSeeder;
        _logger = logger;
    }

    /// <summary>
    /// Manually trigger embedding seeding for all movies.
    /// Call this if startup seeding was skipped (Ollama/ChromaDB not ready).
    /// This operation can take 2-5 minutes depending on your machine.
    /// </summary>
    [HttpPost("seed-embeddings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SeedEmbeddings()
    {
        try
        {
            _logger.LogInformation("Manual embedding seed triggered via admin endpoint.");
            await _embeddingSeeder.SeedEmbeddingsAsync();
            return Ok(new
            {
                Message = "Embedding seeding completed successfully.",
                Note = "All movies have been indexed into ChromaDB vector store."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Embedding seeding failed.");
            return StatusCode(503, new
            {
                Error = "Embedding seeding failed. Ensure Ollama and ChromaDB are running.",
                Detail = ex.Message,
                OllamaCheck = "curl http://localhost:11434/api/tags",
                ChromaCheck = "curl http://localhost:8000/api/v1/heartbeat"
            });
        }
    }
}
