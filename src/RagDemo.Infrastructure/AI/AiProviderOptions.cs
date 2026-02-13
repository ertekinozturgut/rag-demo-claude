namespace RagDemo.Infrastructure.AI;

public class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public string Type { get; set; } = "Ollama"; // "Ollama" or "AzureOpenAI"

    public OllamaOptions Ollama { get; set; } = new();
    public AzureOpenAIOptions AzureOpenAI { get; set; } = new();
    public string SystemPrompt { get; set; } = """
        Sen yardımcı bir asistansın. Sana verilen bağlam bilgilerini kullanarak kullanıcının sorularını yanıtla.
        Eğer bağlam bilgisinde sorunun cevabı yoksa, bunu belirt ve genel bilginle yardımcı olmaya çalış.
        Yanıtlarını Türkçe ver (kullanıcı farklı bir dil kullanmadıkça).
        Kaynak belgelere atıfta bulun.
        """;
}

public class OllamaOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";
    public string ChatModel { get; set; } = "llama3.2";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
}

public class AzureOpenAIOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ChatDeployment { get; set; } = "gpt-4o";
    public string EmbeddingDeployment { get; set; } = "text-embedding-3-small";
}
