using Microsoft.Extensions.VectorData;

namespace RagDemo.Core.Models;

public class DocumentChunk
{
    [VectorStoreRecordKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [VectorStoreRecordData(IsFilterable = true)]
    public string DocumentId { get; set; } = string.Empty;

    [VectorStoreRecordData(IsFullTextSearchable = true)]
    public string Content { get; set; } = string.Empty;

    [VectorStoreRecordData(IsFilterable = true)]
    public string FileName { get; set; } = string.Empty;

    [VectorStoreRecordData]
    public int ChunkIndex { get; set; }

    [VectorStoreRecordData]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Embedding vektörü. Boyut kullanılan modele göre değişir:
    /// - nomic-embed-text (Ollama): 768
    /// - text-embedding-3-small (Azure): 1536
    /// Gerçek boyut VectorStore:EmbeddingDimension konfigürasyonundan alınır.
    /// </summary>
    [VectorStoreRecordVector(Dimensions: 768, DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> Embedding { get; set; }
}
