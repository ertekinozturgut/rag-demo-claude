using RagDemo.Api.Middleware;
using RagDemo.Core.Interfaces;
using RagDemo.Infrastructure.Configuration;
using RagDemo.Infrastructure.Documents;

var builder = WebApplication.CreateBuilder(args);

// CORS - iframe embedding desteği
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowIframe", policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("AllowedOrigins")
            .Get<string[]>() ?? new[] { "*" };

        if (allowedOrigins.Contains("*"))
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "RAG Chatbot API", Version = "v1" });
});

// RAG Infrastructure
builder.Services.AddRagInfrastructure(builder.Configuration);

// Upload dizini
var uploadPath = builder.Configuration
    .GetSection(DocumentProcessingOptions.SectionName)
    .GetValue<string>("UploadPath") ?? "uploads";
Directory.CreateDirectory(uploadPath);

var app = builder.Build();

// Global exception handling
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Vector store başlatma
using (var scope = app.Services.CreateScope())
{
    var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStoreService>();
    try
    {
        await vectorStore.InitializeAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex,
            "Qdrant'a bağlanılamadı. Uygulama başlatıldı ama vektör araması çalışmayacak. " +
            "docker-compose up ile Qdrant'ı başlatın.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowIframe");

// iframe güvenlik başlıkları
app.Use(async (context, next) =>
{
    context.Response.Headers.Remove("X-Frame-Options");
    context.Response.Headers.Append("Content-Security-Policy", "frame-ancestors *");
    await next();
});

app.UseStaticFiles();
app.MapControllers();

// Chat widget ana sayfası
app.MapFallbackToFile("chat.html");

app.Run();
