using RagDemo.Core.Models;

namespace RagDemo.Core.Interfaces;

public interface IAiService
{
    IAsyncEnumerable<string> GetStreamingResponseAsync(
        string query,
        IEnumerable<string> contextChunks,
        IEnumerable<ChatMessage> chatHistory,
        CancellationToken cancellationToken = default);

    Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default);

    Task<IList<ReadOnlyMemory<float>>> GenerateEmbeddingsAsync(
        IList<string> texts,
        CancellationToken cancellationToken = default);
}
