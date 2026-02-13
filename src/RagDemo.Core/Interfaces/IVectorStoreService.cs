using RagDemo.Core.Models;

namespace RagDemo.Core.Interfaces;

public interface IVectorStoreService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task UpsertChunksAsync(
        IEnumerable<DocumentChunk> chunks,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<DocumentChunk>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int topK = 5,
        CancellationToken cancellationToken = default);

    Task DeleteByDocumentIdAsync(
        string documentId,
        CancellationToken cancellationToken = default);
}
