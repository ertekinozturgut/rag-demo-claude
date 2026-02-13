using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;
using RagDemo.Core.Interfaces;
using RagDemo.Core.Models;

namespace RagDemo.Infrastructure.AI;

public class SemanticKernelAiService : IAiService
{
    private readonly Kernel _kernel;
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly AiProviderOptions _options;

    public SemanticKernelAiService(
        Kernel kernel,
        ITextEmbeddingGenerationService embeddingService,
        IOptions<AiProviderOptions> options)
    {
        _kernel = kernel;
        _embeddingService = embeddingService;
        _options = options.Value;
    }

    public async IAsyncEnumerable<string> GetStreamingResponseAsync(
        string query,
        IEnumerable<string> contextChunks,
        IEnumerable<ChatMessage> chatHistory,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var chatService = _kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory();

        var systemPrompt = BuildSystemPrompt(contextChunks);
        history.AddSystemMessage(systemPrompt);

        foreach (var msg in chatHistory)
        {
            if (msg.Role == "user")
                history.AddUserMessage(msg.Content);
            else
                history.AddAssistantMessage(msg.Content);
        }

        history.AddUserMessage(query);

        await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
            history, kernel: _kernel, cancellationToken: cancellationToken))
        {
            if (chunk.Content is not null)
                yield return chunk.Content;
        }
    }

    public async Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(
            new List<string> { text }, cancellationToken: cancellationToken);
        return embeddings[0];
    }

    public async Task<IList<ReadOnlyMemory<float>>> GenerateEmbeddingsAsync(
        IList<string> texts,
        CancellationToken cancellationToken = default)
    {
        return await _embeddingService.GenerateEmbeddingsAsync(
            texts, cancellationToken: cancellationToken);
    }

    private string BuildSystemPrompt(IEnumerable<string> contextChunks)
    {
        var chunks = contextChunks.ToList();
        if (chunks.Count == 0)
            return _options.SystemPrompt;

        var contextSection = string.Join("\n\n---\n\n", chunks.Select((c, i) => $"[Kaynak {i + 1}]\n{c}"));

        return $"""
            {_options.SystemPrompt}

            Aşağıda kullanıcının sorusuyla ilgili bağlam bilgileri bulunmaktadır:

            {contextSection}

            Bu bağlam bilgilerini kullanarak soruyu yanıtla. Yanıtında hangi kaynaklardan yararlandığını belirt.
            """;
    }
}
