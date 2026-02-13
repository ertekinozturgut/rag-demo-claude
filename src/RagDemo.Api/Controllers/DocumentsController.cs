using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;
using RagDemo.Infrastructure.Documents;

namespace RagDemo.Api.Controllers;

[ApiController]
[Route("api/documents")]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentProcessor _documentProcessor;
    private readonly IAiService _aiService;
    private readonly IVectorStoreService _vectorStoreService;
    private readonly DocumentProcessingOptions _options;
    private readonly ILogger<DocumentsController> _logger;

    private static readonly ConcurrentDictionary<string, DocumentInfo> Documents = new();

    public DocumentsController(
        IDocumentProcessor documentProcessor,
        IAiService aiService,
        IVectorStoreService vectorStoreService,
        IOptions<DocumentProcessingOptions> options,
        ILogger<DocumentsController> logger)
    {
        _documentProcessor = documentProcessor;
        _aiService = aiService;
        _vectorStoreService = vectorStoreService;
        _options = options.Value;
        _logger = logger;
    }

    [HttpGet]
    public ActionResult<IEnumerable<DocumentInfo>> GetDocuments()
    {
        var docs = Documents.Values
            .OrderByDescending(d => d.UploadedAt)
            .ToList();
        return Ok(docs);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50MB
    public async Task<ActionResult<DocumentInfo>> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
            return BadRequest(new { error = "Dosya boş" });

        if (!_documentProcessor.CanProcess(file.ContentType))
            return BadRequest(new { error = $"Desteklenmeyen dosya türü: {file.ContentType}. Desteklenen: PDF, TXT, MD, CSV" });

        var docInfo = new DocumentInfo
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            FileSize = file.Length,
            Status = "Processing"
        };
        Documents[docInfo.Id] = docInfo;

        try
        {
            // Dosyayı kaydet
            var filePath = Path.Combine(_options.UploadPath, $"{docInfo.Id}_{file.FileName}");
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Metin çıkar ve chunk'la
            await using var fileStream = file.OpenReadStream();
            var chunks = await _documentProcessor.ExtractAndChunkAsync(
                fileStream, file.FileName, file.ContentType, cancellationToken);

            if (chunks.Count == 0)
            {
                docInfo.Status = "Failed";
                return BadRequest(new { error = "Dosyadan metin çıkarılamadı" });
            }

            // Embedding oluştur
            var embeddings = await _aiService.GenerateEmbeddingsAsync(
                chunks, cancellationToken);

            // Vektör veritabanına ekle
            var documentChunks = chunks.Select((text, index) => new DocumentChunk
            {
                DocumentId = docInfo.Id,
                Content = text,
                FileName = file.FileName,
                ChunkIndex = index,
                Embedding = embeddings[index]
            }).ToList();

            await _vectorStoreService.UpsertChunksAsync(documentChunks, cancellationToken);

            docInfo.ChunkCount = chunks.Count;
            docInfo.Status = "Indexed";

            _logger.LogInformation(
                "Doküman yüklendi ve indexlendi: {FileName}, {ChunkCount} chunk",
                file.FileName, chunks.Count);

            return Ok(docInfo);
        }
        catch (Exception ex)
        {
            docInfo.Status = "Failed";
            _logger.LogError(ex, "Doküman işleme hatası: {FileName}", file.FileName);
            return StatusCode(500, new { error = "Doküman işlenirken hata oluştu", details = ex.Message });
        }
    }

    [HttpDelete("{documentId}")]
    public async Task<ActionResult> Delete(string documentId, CancellationToken cancellationToken)
    {
        if (!Documents.TryRemove(documentId, out var doc))
            return NotFound(new { error = "Doküman bulunamadı" });

        try
        {
            await _vectorStoreService.DeleteByDocumentIdAsync(documentId, cancellationToken);

            // Dosyayı sil
            var filePath = Path.Combine(_options.UploadPath, $"{documentId}_{doc.FileName}");
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            _logger.LogInformation("Doküman silindi: {FileName}", doc.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Doküman silinirken hata: {DocumentId}", documentId);
        }

        return NoContent();
    }

    [HttpGet("{documentId}")]
    public ActionResult<DocumentInfo> GetDocument(string documentId)
    {
        if (!Documents.TryGetValue(documentId, out var doc))
            return NotFound(new { error = "Doküman bulunamadı" });
        return Ok(doc);
    }
}
