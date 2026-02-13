using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RagDemo.Infrastructure.AI;
using RagDemo.Infrastructure.VectorStore;

namespace RagDemo.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly IOptions<AiProviderOptions> _aiOptions;
    private readonly IOptions<VectorStoreOptions> _vectorStoreOptions;

    public HealthController(
        IOptions<AiProviderOptions> aiOptions,
        IOptions<VectorStoreOptions> vectorStoreOptions)
    {
        _aiOptions = aiOptions;
        _vectorStoreOptions = vectorStoreOptions;
    }

    [HttpGet]
    public async Task<ActionResult> Health()
    {
        var aiConfig = _aiOptions.Value;
        var vectorConfig = _vectorStoreOptions.Value;

        var checks = new Dictionary<string, ServiceHealth>();

        // Qdrant check
        checks["qdrant"] = await CheckServiceAsync(vectorConfig.QdrantEndpoint.Replace("6334", "6333"));

        // AI Provider check
        if (aiConfig.Type.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
        {
            checks["ollama"] = await CheckServiceAsync(aiConfig.Ollama.Endpoint);
        }
        else
        {
            checks["azureOpenAI"] = new ServiceHealth
            {
                Status = !string.IsNullOrEmpty(aiConfig.AzureOpenAI.ApiKey) ? "configured" : "not_configured",
                Endpoint = aiConfig.AzureOpenAI.Endpoint
            };
        }

        var allHealthy = checks.Values.All(c => c.Status == "healthy" || c.Status == "configured");

        return Ok(new
        {
            status = allHealthy ? "healthy" : "degraded",
            timestamp = DateTime.UtcNow,
            provider = aiConfig.Type,
            services = checks
        });
    }

    private static async Task<ServiceHealth> CheckServiceAsync(string endpoint)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var response = await http.GetAsync(endpoint);
            return new ServiceHealth
            {
                Status = response.IsSuccessStatusCode ? "healthy" : "unhealthy",
                Endpoint = endpoint
            };
        }
        catch
        {
            return new ServiceHealth
            {
                Status = "unreachable",
                Endpoint = endpoint
            };
        }
    }

    private class ServiceHealth
    {
        public string Status { get; set; } = "unknown";
        public string Endpoint { get; set; } = string.Empty;
    }
}
