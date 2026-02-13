using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;

namespace RagDemo.Api.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly IAiService _aiService;
    private readonly IVectorStoreService _vectorStoreService;
    private readonly IChatMemoryService _chatMemoryService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IAiService aiService,
        IVectorStoreService vectorStoreService,
        IChatMemoryService chatMemoryService,
        ILogger<ChatController> logger)
    {
        _aiService = aiService;
        _vectorStoreService = vectorStoreService;
        _chatMemoryService = chatMemoryService;
        _logger = logger;
    }

    [HttpPost("sessions")]
    public async Task<ActionResult<ChatSession>> CreateSession()
    {
        var session = await _chatMemoryService.CreateSessionAsync();
        return Ok(session);
    }

    [HttpGet("sessions")]
    public async Task<ActionResult<IEnumerable<ChatSession>>> GetSessions()
    {
        var sessions = await _chatMemoryService.GetAllSessionsAsync();
        return Ok(sessions);
    }

    [HttpGet("sessions/{sessionId}")]
    public async Task<ActionResult<ChatSession>> GetSession(string sessionId)
    {
        var session = await _chatMemoryService.GetSessionAsync(sessionId);
        if (session is null)
            return NotFound(new { error = "Oturum bulunamadı" });
        return Ok(session);
    }

    [HttpDelete("sessions/{sessionId}")]
    public async Task<ActionResult> DeleteSession(string sessionId)
    {
        await _chatMemoryService.DeleteSessionAsync(sessionId);
        return NoContent();
    }

    [HttpGet("sessions/{sessionId}/history")]
    public async Task<ActionResult<IEnumerable<ChatMessage>>> GetHistory(
        string sessionId,
        [FromQuery] int lastN = 50)
    {
        var history = await _chatMemoryService.GetHistoryAsync(sessionId, lastN);
        return Ok(history);
    }

    [HttpPost("sessions/{sessionId}/messages")]
    public async Task SendMessage(
        string sessionId,
        [FromBody] SendMessageRequest request)
    {
        var session = await _chatMemoryService.GetSessionAsync(sessionId);
        if (session is null)
        {
            Response.StatusCode = 404;
            await Response.WriteAsync(JsonSerializer.Serialize(new { error = "Oturum bulunamadı" }));
            return;
        }

        // SSE headers
        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");
        Response.Headers.Append("X-Accel-Buffering", "no");

        // Kullanıcı mesajını kaydet
        var userMessage = new ChatMessage
        {
            SessionId = sessionId,
            Role = "user",
            Content = request.Message
        };
        await _chatMemoryService.AddMessageAsync(sessionId, userMessage);

        // RAG: Vektör araması
        var contextChunks = new List<string>();
        var sourceDocuments = new List<string>();
        try
        {
            var queryEmbedding = await _aiService.GenerateEmbeddingAsync(request.Message);
            var searchResults = await _vectorStoreService.SearchAsync(queryEmbedding, topK: 5);
            var results = searchResults.ToList();

            contextChunks = results.Select(r => r.Content).ToList();
            sourceDocuments = results.Select(r => r.FileName).Distinct().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Vektör araması sırasında hata oluştu. Bağlam olmadan devam ediliyor.");
        }

        // Kaynak bilgisi gönder
        if (sourceDocuments.Count > 0)
        {
            var sourcesData = JsonSerializer.Serialize(new { sources = sourceDocuments });
            await Response.WriteAsync($"event: sources\ndata: {sourcesData}\n\n");
            await Response.Body.FlushAsync();
        }

        // Sohbet geçmişi
        var history = await _chatMemoryService.GetHistoryAsync(sessionId, lastN: 20);
        var historyList = history.Where(m => m.Id != userMessage.Id).ToList();

        // Streaming yanıt
        var fullResponse = new StringBuilder();
        try
        {
            await foreach (var chunk in _aiService.GetStreamingResponseAsync(
                request.Message, contextChunks, historyList, HttpContext.RequestAborted))
            {
                fullResponse.Append(chunk);
                var data = JsonSerializer.Serialize(new { content = chunk });
                await Response.WriteAsync($"data: {data}\n\n");
                await Response.Body.FlushAsync();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("İstemci bağlantıyı kapattı");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI yanıt üretimi sırasında hata");
            var errorData = JsonSerializer.Serialize(new { error = "Yanıt üretilirken hata oluştu" });
            await Response.WriteAsync($"event: error\ndata: {errorData}\n\n");
            await Response.Body.FlushAsync();
        }

        // Asistan mesajını kaydet
        if (fullResponse.Length > 0)
        {
            var assistantMessage = new ChatMessage
            {
                SessionId = sessionId,
                Role = "assistant",
                Content = fullResponse.ToString(),
                SourceDocuments = sourceDocuments.Count > 0 ? sourceDocuments : null
            };
            await _chatMemoryService.AddMessageAsync(sessionId, assistantMessage);
        }

        await Response.WriteAsync("data: [DONE]\n\n");
        await Response.Body.FlushAsync();
    }
}

public class SendMessageRequest
{
    public string Message { get; set; } = string.Empty;
}
