using System.Collections.Concurrent;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;

namespace RagDemo.Infrastructure.Memory;

public class InMemoryChatMemoryService : IChatMemoryService
{
    private readonly ConcurrentDictionary<string, ChatSession> _sessions = new();

    public Task<ChatSession> CreateSessionAsync(CancellationToken cancellationToken = default)
    {
        var session = new ChatSession();
        _sessions[session.Id] = session;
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
        _sessions.TryRemove(sessionId, out _);
        return Task.CompletedTask;
    }
}
