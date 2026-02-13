using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;

namespace RagDemo.Infrastructure.Memory;

public class FileBasedChatMemoryOptions
{
    public const string SectionName = "ChatMemory";
    public string StoragePath { get; set; } = "chat_sessions";
    public bool PersistToDisk { get; set; } = true;
}

/// <summary>
/// Dosya tabanlı kalıcı sohbet hafızası.
/// Her oturum ayrı bir JSON dosyasında saklanır.
/// Uygulama yeniden başlatıldığında geçmiş korunur.
/// </summary>
public class FileBasedChatMemoryService : IChatMemoryService
{
    private readonly ConcurrentDictionary<string, ChatSession> _sessions = new();
    private readonly FileBasedChatMemoryOptions _options;
    private readonly ILogger<FileBasedChatMemoryService> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public FileBasedChatMemoryService(
        IOptions<FileBasedChatMemoryOptions> options,
        ILogger<FileBasedChatMemoryService> logger)
    {
        _options = options.Value;
        _logger = logger;

        Directory.CreateDirectory(_options.StoragePath);
        LoadSessionsFromDisk();
    }

    public Task<ChatSession> CreateSessionAsync(CancellationToken cancellationToken = default)
    {
        var session = new ChatSession();
        _sessions[session.Id] = session;
        SaveSessionToDisk(session);
        return Task.FromResult(session);
    }

    public Task<ChatSession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }

    public Task<IEnumerable<ChatSession>> GetAllSessionsAsync(CancellationToken cancellationToken = default)
    {
        var sessions = _sessions.Values
            .OrderByDescending(s => s.LastMessageAt)
            .AsEnumerable();
        return Task.FromResult(sessions);
    }

    public Task AddMessageAsync(string sessionId, ChatMessage message, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            message.SessionId = sessionId;
            session.Messages.Add(message);
            session.LastMessageAt = DateTime.UtcNow;

            if (session.Messages.Count == 1 && message.Role == "user")
            {
                session.Title = message.Content.Length > 50
                    ? message.Content[..50] + "..."
                    : message.Content;
            }

            SaveSessionToDisk(session);
        }

        return Task.CompletedTask;
    }

    public Task<IEnumerable<ChatMessage>> GetHistoryAsync(
        string sessionId,
        int lastN = 20,
        CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            var messages = session.Messages
                .OrderBy(m => m.Timestamp)
                .TakeLast(lastN)
                .AsEnumerable();
            return Task.FromResult(messages);
        }

        return Task.FromResult(Enumerable.Empty<ChatMessage>());
    }

    public Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryRemove(sessionId, out _))
        {
            DeleteSessionFromDisk(sessionId);
        }
        return Task.CompletedTask;
    }

    private void LoadSessionsFromDisk()
    {
        if (!_options.PersistToDisk) return;

        try
        {
            var files = Directory.GetFiles(_options.StoragePath, "*.json");
            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var session = JsonSerializer.Deserialize<ChatSession>(json, JsonOptions);
                    if (session != null)
                    {
                        _sessions[session.Id] = session;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Oturum dosyası okunamadı: {File}", file);
                }
            }

            _logger.LogInformation("{Count} sohbet oturumu diskten yüklendi", _sessions.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oturumlar diskten yüklenirken hata");
        }
    }

    private void SaveSessionToDisk(ChatSession session)
    {
        if (!_options.PersistToDisk) return;

        try
        {
            var filePath = Path.Combine(_options.StoragePath, $"{session.Id}.json");
            var json = JsonSerializer.Serialize(session, JsonOptions);
            File.WriteAllText(filePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oturum dosyaya yazılamadı: {SessionId}", session.Id);
        }
    }

    private void DeleteSessionFromDisk(string sessionId)
    {
        if (!_options.PersistToDisk) return;

        try
        {
            var filePath = Path.Combine(_options.StoragePath, $"{sessionId}.json");
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oturum dosyası silinemedi: {SessionId}", sessionId);
        }
    }
}
