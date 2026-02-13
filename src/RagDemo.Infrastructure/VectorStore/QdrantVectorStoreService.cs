using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;

namespace RagDemo.Infrastructure.VectorStore;

public class QdrantVectorStoreService : IVectorStoreService
{
    private readonly QdrantClient _client;
    private readonly VectorStoreOptions _options;
    private readonly ILogger<QdrantVectorStoreService> _logger;

    public QdrantVectorStoreService(
        IOptions<VectorStoreOptions> options,
        ILogger<QdrantVectorStoreService> logger)
    {
        _options = options.Value;
        _logger = logger;

        var uri = new Uri(_options.QdrantEndpoint);
        var isHttps = uri.Scheme == "https";

        if (!string.IsNullOrEmpty(_options.ApiKey))
        {
            // Qdrant Cloud bağlantısı (API key ile)
            _client = new QdrantClient(
                uri.Host,
                port: isHttps ? 6334 : uri.Port,
                https: isHttps,
                apiKey: _options.ApiKey);
            _logger.LogInformation("Qdrant Cloud'a bağlanılıyor: {Host}", uri.Host);
        }
        else
        {
            // Lokal Qdrant bağlantısı
            _client = new QdrantClient(uri.Host, uri.Port, https: isHttps);
        }
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var collections = await _client.ListCollectionsAsync(cancellationToken);
            if (collections.All(c => c != _options.CollectionName))
            {
                await _client.CreateCollectionAsync(
                    _options.CollectionName,
                    new VectorParams
                    {
                        Size = (ulong)_options.EmbeddingDimension,
                        Distance = Distance.Cosine
                    },
                    cancellationToken: cancellationToken);

                _logger.LogInformation("Qdrant koleksiyonu oluşturuldu: {Collection}", _options.CollectionName);
            }
            else
            {
                _logger.LogInformation("Qdrant koleksiyonu mevcut: {Collection}", _options.CollectionName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Qdrant bağlantı hatası. Qdrant'ın çalıştığından emin olun: {Endpoint}", _options.QdrantEndpoint);
            throw;
        }
    }

    public async Task UpsertChunksAsync(
        IEnumerable<DocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        var chunkList = chunks.ToList();
        if (chunkList.Count == 0) return;

        var points = chunkList.Select(chunk => new PointStruct
        {
            Id = new PointId { Uuid = chunk.Id },
            Vectors = chunk.Embedding.ToArray(),
            Payload =
            {
                ["documentId"] = chunk.DocumentId,
                ["content"] = chunk.Content,
                ["fileName"] = chunk.FileName,
                ["chunkIndex"] = chunk.ChunkIndex,
                ["createdAt"] = chunk.CreatedAt.ToString("O")
            }
        }).ToList();

        await _client.UpsertAsync(
            _options.CollectionName,
            points,
            cancellationToken: cancellationToken);

        _logger.LogInformation("{Count} chunk Qdrant'a eklendi", chunkList.Count);
    }

    public async Task<IEnumerable<DocumentChunk>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int topK = 5,
        CancellationToken cancellationToken = default)
    {
        var results = await _client.SearchAsync(
            _options.CollectionName,
            queryEmbedding.ToArray(),
            limit: (ulong)topK,
            cancellationToken: cancellationToken);

        return results.Select(r => new DocumentChunk
        {
            Id = r.Id.Uuid,
            DocumentId = r.Payload["documentId"].StringValue,
            Content = r.Payload["content"].StringValue,
            FileName = r.Payload["fileName"].StringValue,
            ChunkIndex = (int)r.Payload["chunkIndex"].IntegerValue,
        }).ToList();
    }

    public async Task DeleteByDocumentIdAsync(
        string documentId,
        CancellationToken cancellationToken = default)
    {
        await _client.DeleteAsync(
            _options.CollectionName,
            new Filter
            {
                Must =
                {
                    new Condition
                    {
                        Field = new FieldCondition
                        {
                            Key = "documentId",
                            Match = new Match { Keyword = documentId }
                        }
                    }
                }
            },
            cancellationToken: cancellationToken);

        _logger.LogInformation("Doküman chunk'ları silindi: {DocumentId}", documentId);
    }
}
