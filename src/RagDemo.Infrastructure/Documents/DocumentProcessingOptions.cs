namespace RagDemo.Infrastructure.Documents;

public class DocumentProcessingOptions
{
    public const string SectionName = "DocumentProcessing";

    public int ChunkSize { get; set; } = 500;
    public int ChunkOverlap { get; set; } = 100;
    public string UploadPath { get; set; } = "uploads";
}
