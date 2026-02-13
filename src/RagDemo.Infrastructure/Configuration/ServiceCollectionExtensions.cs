using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using RagDemo.Core.Interfaces;
using RagDemo.Infrastructure.AI;
using RagDemo.Infrastructure.Documents;
using RagDemo.Infrastructure.Memory;
using RagDemo.Infrastructure.VectorStore;

namespace RagDemo.Infrastructure.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRagInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options
        services.Configure<AiProviderOptions>(configuration.GetSection(AiProviderOptions.SectionName));
        services.Configure<VectorStoreOptions>(configuration.GetSection(VectorStoreOptions.SectionName));
        services.Configure<DocumentProcessingOptions>(configuration.GetSection(DocumentProcessingOptions.SectionName));
        services.Configure<FileBasedChatMemoryOptions>(configuration.GetSection(FileBasedChatMemoryOptions.SectionName));

        // AI Provider (Semantic Kernel)
        var aiOptions = configuration.GetSection(AiProviderOptions.SectionName).Get<AiProviderOptions>()
            ?? new AiProviderOptions();

        var kernelBuilder = services.AddKernel();

        switch (aiOptions.Type.ToLowerInvariant())
        {
            case "ollama":
                var ollamaUri = new Uri(aiOptions.Ollama.Endpoint);
                kernelBuilder.AddOllamaChatCompletion(
                    aiOptions.Ollama.ChatModel,
                    ollamaUri);
                kernelBuilder.AddOllamaTextEmbeddingGeneration(
                    aiOptions.Ollama.EmbeddingModel,
                    ollamaUri);
                break;

            case "azureopenai":
                kernelBuilder.AddAzureOpenAIChatCompletion(
                    aiOptions.AzureOpenAI.ChatDeployment,
                    aiOptions.AzureOpenAI.Endpoint,
                    aiOptions.AzureOpenAI.ApiKey);
                kernelBuilder.AddAzureOpenAITextEmbeddingGeneration(
                    aiOptions.AzureOpenAI.EmbeddingDeployment,
                    aiOptions.AzureOpenAI.Endpoint,
                    aiOptions.AzureOpenAI.ApiKey);
                break;

            default:
                throw new InvalidOperationException(
                    $"Desteklenmeyen AI sağlayıcı: {aiOptions.Type}. 'Ollama' veya 'AzureOpenAI' kullanın.");
        }

        // Services
        services.AddScoped<IAiService, SemanticKernelAiService>();
        services.AddSingleton<IVectorStoreService, QdrantVectorStoreService>();
        services.AddSingleton<IDocumentProcessor, DocumentProcessor>();

        // Chat Memory - kalıcı dosya tabanlı hafıza
        var memoryOptions = configuration.GetSection(FileBasedChatMemoryOptions.SectionName)
            .Get<FileBasedChatMemoryOptions>() ?? new FileBasedChatMemoryOptions();

        if (memoryOptions.PersistToDisk)
            services.AddSingleton<IChatMemoryService, FileBasedChatMemoryService>();
        else
            services.AddSingleton<IChatMemoryService, InMemoryChatMemoryService>();

        return services;
    }
}
