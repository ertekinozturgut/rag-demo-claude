using RagDemo.Core.Models;

namespace RagDemo.Core.Interfaces;

public interface IChatMemoryService
{
    Task<ChatSession> CreateSessionAsync(CancellationToken cancellationToken = default);
    Task<ChatSession?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ChatSession>> GetAllSessionsAsync(CancellationToken cancellationToken = default);
    Task AddMessageAsync(string sessionId, ChatMessage message, CancellationToken cancellationToken = default);
    Task<IEnumerable<ChatMessage>> GetHistoryAsync(string sessionId, int lastN = 20, CancellationToken cancellationToken = default);
    Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default);
}
