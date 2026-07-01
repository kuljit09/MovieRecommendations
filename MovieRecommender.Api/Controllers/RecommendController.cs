using Microsoft.AspNetCore.Mvc;
using MovieRecommender.Core.DTOs;
using MovieRecommender.Core.Interfaces;

namespace MovieRecommender.Api.Controllers;

/// <summary>
/// Core GenAI endpoint — uses RAG pipeline with vector search and Ollama LLM
/// to recommend movies based on the user's watch history.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class RecommendController : ControllerBase
{
    private readonly IRagService _ragService;
    private readonly ILogger<RecommendController> _logger;

    public RecommendController(IRagService ragService, ILogger<RecommendController> logger)
    {
        _ragService = ragService;
        _logger = logger;
    }

    /// <summary>
    /// Get AI-powered movie recommendations for a user.
    /// Uses RAG: watch history → embedding → vector search → Ollama LLM explanation.
    /// </summary>
    /// <remarks>
    /// Sample request:
    ///     POST /api/recommend
    ///     {
    ///       "userId": 1,
    ///       "topK": 5,
    ///       "additionalPreference": "I love mind-bending plots"
    ///     }
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(RecommendationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetRecommendations([FromBody] RecommendationRequest request)
    {
        if (request.UserId <= 0)
            return BadRequest("UserId must be a positive integer.");

        if (request.TopK is < 1 or > 20)
            return BadRequest("TopK must be between 1 and 20.");

        try
        {
            _logger.LogInformation(
                "Processing recommendation request for UserId={UserId}, TopK={TopK}",
                request.UserId, request.TopK);

            var response = await _ragService.GetRecommendationsAsync(request);
            return Ok(response);
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("Connection refused"))
        {
            return StatusCode(503,
                "Ollama or ChromaDB is not running. Please start them first. " +
                "See README for setup instructions.");
        }
    }
}

/// <summary>
/// Conversational AI endpoint — chat about movies with context from the user's history.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChatController : ControllerBase
{
    private readonly IRagService _ragService;

    public ChatController(IRagService ragService)
    {
        _ragService = ragService;
    }

    /// <summary>
    /// Send a chat message about movies. The AI has context of the user's watch history.
    /// Example: "What should I watch this weekend similar to Inception?"
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ChatResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        if (request.UserId <= 0)
            return BadRequest("UserId must be a positive integer.");
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Message cannot be empty.");

        try
        {
            var response = await _ragService.ChatAsync(request);
            return Ok(response);
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("Connection refused"))
        {
            return StatusCode(503, "Ollama is not running. Please start it first.");
        }
    }
}
