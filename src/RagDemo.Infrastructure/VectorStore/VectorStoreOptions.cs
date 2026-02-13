namespace RagDemo.Infrastructure.VectorStore;

public class VectorStoreOptions
{
    public const string SectionName = "VectorStore";

    public string QdrantEndpoint { get; set; } = "http://localhost:6334";
    public string CollectionName { get; set; } = "documents";
    public int EmbeddingDimension { get; set; } = 1536;
}
