using System.Text;
using System.Text.Json;
using MovieRecommender.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace MovieRecommender.Infrastructure.Embeddings;

/// <summary>
/// Calls Ollama's /api/embeddings endpoint using the nomic-embed-text model.
/// Ollama must be running locally at http://localhost:11434.
/// Run: ollama pull nomic-embed-text
/// </summary>
public class OllamaEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _http;
    private readonly ILogger<OllamaEmbeddingService> _logger;
    private readonly string _model;
    private readonly string _baseUrl;

    public OllamaEmbeddingService(
        HttpClient http,
        ILogger<OllamaEmbeddingService> logger,
        IConfiguration config)
    {
        _http = http;
        _logger = logger;
        _model = config["Ollama:EmbeddingModel"] ?? "nomic-embed-text";
        _baseUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var requestBody = new
        {
            model = _model,
            prompt = text
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogDebug("Generating embedding for text (length={Length}) using model={Model}", text.Length, _model);

        var response = await _http.PostAsync($"{_baseUrl}/api/embeddings", content);
        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<OllamaEmbeddingResponse>(responseBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (result?.Embedding is null || result.Embedding.Length == 0)
            throw new InvalidOperationException("Ollama returned empty embedding.");

        return result.Embedding;
    }

    private record OllamaEmbeddingResponse(float[] Embedding);
}
