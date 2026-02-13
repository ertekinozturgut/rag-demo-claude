FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY RagDemo.sln ./
COPY src/RagDemo.Core/RagDemo.Core.csproj src/RagDemo.Core/
COPY src/RagDemo.Infrastructure/RagDemo.Infrastructure.csproj src/RagDemo.Infrastructure/
COPY src/RagDemo.Api/RagDemo.Api.csproj src/RagDemo.Api/

# Restore
RUN dotnet restore

# Copy source
COPY src/ src/

# Build
WORKDIR /src/src/RagDemo.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# Dizinleri oluştur
RUN mkdir -p /app/uploads /app/chat_sessions

# PORT: Railway/Render $PORT ortam değişkenini kullanır, varsayılan 5000
ENV ASPNETCORE_URLS=http://+:${PORT:-5000}
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "RagDemo.Api.dll"]
