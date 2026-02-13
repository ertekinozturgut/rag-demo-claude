namespace RagDemo.Infrastructure.VectorStore;

public class VectorStoreOptions
{
    public const string SectionName = "VectorStore";

    public string QdrantEndpoint { get; set; } = "http://localhost:6334";
    public string CollectionName { get; set; } = "documents";
    public int EmbeddingDimension { get; set; } = 768;

    /// <summary>
    /// Qdrant Cloud API anahtarı. Lokal kullanımda boş bırakılır.
    /// Qdrant Cloud: https://cloud.qdrant.io
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
