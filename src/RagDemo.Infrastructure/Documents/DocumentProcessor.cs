using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RagDemo.Core.Interfaces;
using UglyToad.PdfPig;

namespace RagDemo.Infrastructure.Documents;

public class DocumentProcessor : IDocumentProcessor
{
    private readonly DocumentProcessingOptions _options;
    private readonly ILogger<DocumentProcessor> _logger;

    private static readonly HashSet<string> SupportedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "text/plain",
        "text/markdown",
        "application/pdf",
        "text/csv"
    };

    public DocumentProcessor(
        IOptions<DocumentProcessingOptions> options,
        ILogger<DocumentProcessor> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool CanProcess(string contentType)
    {
        return SupportedTypes.Contains(contentType);
    }

    public async Task<IList<string>> ExtractAndChunkAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var text = contentType.ToLowerInvariant() switch
        {
            "application/pdf" => ExtractFromPdf(fileStream),
            _ => await ExtractFromTextAsync(fileStream, cancellationToken)
        };

        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning("Dosyadan metin çıkarılamadı: {FileName}", fileName);
            return Array.Empty<string>();
        }

        var chunks = ChunkText(text);
        _logger.LogInformation("{FileName} dosyasından {Count} chunk oluşturuldu", fileName, chunks.Count);
        return chunks;
    }

    private static string ExtractFromPdf(Stream stream)
    {
        var sb = new StringBuilder();
        using var document = PdfDocument.Open(stream);

        foreach (var page in document.GetPages())
        {
            sb.AppendLine(page.Text);
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static async Task<string> ExtractFromTextAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private IList<string> ChunkText(string text)
    {
        var chunks = new List<string>();
        var words = text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0)
            return chunks;

        var chunkSize = _options.ChunkSize;
        var overlap = _options.ChunkOverlap;

        for (var i = 0; i < words.Length; i += chunkSize - overlap)
        {
            var end = Math.Min(i + chunkSize, words.Length);
            var chunk = string.Join(' ', words[i..end]);

            if (!string.IsNullOrWhiteSpace(chunk))
                chunks.Add(chunk);

            if (end >= words.Length)
                break;
        }

        return chunks;
    }
}
