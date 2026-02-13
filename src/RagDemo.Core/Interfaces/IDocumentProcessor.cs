namespace RagDemo.Core.Interfaces;

public interface IDocumentProcessor
{
    Task<IList<string>> ExtractAndChunkAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);

    bool CanProcess(string contentType);
}
