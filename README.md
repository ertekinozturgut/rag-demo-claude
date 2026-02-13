# RAG Chatbot - .NET + Semantic Kernel + Qdrant

Iframe olarak herhangi bir web sitesine gömülebilen, belge tabanlı RAG (Retrieval-Augmented Generation) chatbot sistemi.

## Mimari

```
┌─────────────────────────────────────────────────────┐
│                   Web Sitesi                        │
│  ┌───────────────────────────────────────────────┐  │
│  │          <iframe> Chat Widget                 │  │
│  │  ┌─────────────────────────────────────────┐  │  │
│  │  │  HTML/CSS/JS Chat UI                    │  │  │
│  │  │  (SSE Streaming)                        │  │  │
│  │  └──────────────┬──────────────────────────┘  │  │
│  └─────────────────┼─────────────────────────────┘  │
└────────────────────┼────────────────────────────────┘
                     │ REST API
┌────────────────────┼────────────────────────────────┐
│  ASP.NET Core API  │                                │
│  ┌─────────────────┴──────────────────────────────┐ │
│  │  Controllers (Chat, Documents)                 │ │
│  ├────────────────────────────────────────────────┤ │
│  │  Semantic Kernel (AI Orchestration)            │ │
│  ├──────────┬──────────────┬──────────────────────┤ │
│  │ Ollama   │ Azure OpenAI │  Chat Memory         │ │
│  │ (Local)  │ (Cloud)      │  (File-Based)        │ │
│  ├──────────┴──────────────┴──────────────────────┤ │
│  │  Qdrant Vector Store                           │ │
│  │  (Embedding Storage & Similarity Search)       │ │
│  └────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────┘
```

## Teknoloji Stack

| Katman | Teknoloji |
|--------|-----------|
| **Backend** | ASP.NET Core 8.0, C# |
| **AI Framework** | Microsoft Semantic Kernel |
| **Local AI** | Ollama (llama3.2, nomic-embed-text) |
| **Cloud AI** | Azure OpenAI (GPT-4o, text-embedding-3-small) |
| **Vector DB** | Qdrant (Docker) |
| **Chat Memory** | Dosya tabanlı kalıcı (JSON) + In-Memory |
| **Frontend** | Vanilla HTML/CSS/JS (iframe-embeddable) |
| **Belge İşleme** | PDF, TXT, MD, CSV desteği |

## Hızlı Başlangıç

### 1. Altyapıyı Başlat

```bash
docker-compose up -d
```

Bu komut Qdrant ve Ollama'yı başlatır:
- **Qdrant Dashboard**: http://localhost:6333/dashboard
- **Ollama API**: http://localhost:11434

### 2. Ollama Modellerini İndir

```bash
# Chat modeli
docker exec -it rag-ollama ollama pull llama3.2

# Embedding modeli
docker exec -it rag-ollama ollama pull nomic-embed-text
```

### 3. Uygulamayı Çalıştır

```bash
cd src/RagDemo.Api
dotnet run
```

Uygulama http://localhost:5000 adresinde çalışacaktır.

### 4. Chat Arayüzüne Eriş

Tarayıcıda http://localhost:5000 adresine gidin.

## Azure OpenAI Kullanımı

`appsettings.json` dosyasında `AiProvider.Type` değerini `AzureOpenAI` olarak değiştirin:

```json
{
  "AiProvider": {
    "Type": "AzureOpenAI",
    "AzureOpenAI": {
      "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
      "ApiKey": "YOUR-API-KEY",
      "ChatDeployment": "gpt-4o",
      "EmbeddingDeployment": "text-embedding-3-small"
    }
  }
}
```

## Web Sitesine Iframe Olarak Ekleme

### Yöntem 1: Embed Script (Önerilen)

Sitenizin HTML'ine aşağıdaki scripti ekleyin:

```html
<script src="http://localhost:5000/embed.js" data-server="http://localhost:5000"></script>
```

Bu, sayfanın sağ alt köşesinde bir chat baloncuğu oluşturur.

**Opsiyonel parametreler:**

| Parametre | Varsayılan | Açıklama |
|-----------|-----------|----------|
| `data-server` | Current origin | API sunucu adresi |
| `data-position` | `bottom-right` | `bottom-right` veya `bottom-left` |
| `data-width` | `400` | Chat penceresi genişliği (px) |
| `data-height` | `600` | Chat penceresi yüksekliği (px) |
| `data-button-color` | `#4f46e5` | Buton rengi |

### Yöntem 2: Doğrudan Iframe

```html
<iframe
    src="http://localhost:5000/chat.html"
    width="400"
    height="600"
    style="border: none; border-radius: 12px; box-shadow: 0 4px 12px rgba(0,0,0,0.1);"
></iframe>
```

## API Endpoints

### Chat

| Method | Endpoint | Açıklama |
|--------|----------|----------|
| `POST` | `/api/chat/sessions` | Yeni sohbet oturumu oluştur |
| `GET` | `/api/chat/sessions` | Tüm oturumları listele |
| `GET` | `/api/chat/sessions/{id}` | Oturum detayı |
| `DELETE` | `/api/chat/sessions/{id}` | Oturumu sil |
| `GET` | `/api/chat/sessions/{id}/history` | Sohbet geçmişi |
| `POST` | `/api/chat/sessions/{id}/messages` | Mesaj gönder (SSE streaming) |

### Belgeler

| Method | Endpoint | Açıklama |
|--------|----------|----------|
| `GET` | `/api/documents` | Yüklü belgeleri listele |
| `POST` | `/api/documents/upload` | Belge yükle ve indexle |
| `GET` | `/api/documents/{id}` | Belge detayı |
| `DELETE` | `/api/documents/{id}` | Belgeyi sil |

### Sistem

| Method | Endpoint | Açıklama |
|--------|----------|----------|
| `GET` | `/api/health` | Sistem sağlık durumu (Qdrant, AI provider) |

### Yönetim Paneli

http://localhost:5000/admin.html adresinden belgeleri, oturumları ve sistem durumunu yönetebilirsiniz.

## Docker ile Tam Çalıştırma

Tüm sistemi (API + Qdrant + Ollama) tek komutla Docker'da çalıştırabilirsiniz:

```bash
docker-compose --profile api up -d
```

## Proje Yapısı

```
RagDemo.sln
├── src/
│   ├── RagDemo.Core/              # Domain katmanı
│   │   ├── Models/                # DocumentChunk, ChatSession, vs.
│   │   └── Interfaces/            # IAiService, IVectorStoreService, vs.
│   │
│   ├── RagDemo.Infrastructure/    # Altyapı katmanı
│   │   ├── AI/                    # Semantic Kernel entegrasyonu
│   │   ├── VectorStore/           # Qdrant bağlantısı
│   │   ├── Memory/                # In-Memory chat geçmişi
│   │   ├── Documents/             # Belge işleme (chunk, extract)
│   │   └── Configuration/         # DI extension methods
│   │
│   └── RagDemo.Api/               # Web API katmanı
│       ├── Controllers/           # Chat, Documents API
│       ├── wwwroot/               # Chat widget (HTML/CSS/JS)
│       └── Properties/            # Launch settings
│
├── docker-compose.yml             # Qdrant + Ollama
└── README.md
```

## Vector DB Yönetimi

Qdrant Dashboard üzerinden vektör veritabanını görsel olarak yönetebilirsiniz:

1. http://localhost:6333/dashboard adresine gidin
2. **Collections**: Koleksiyonları görüntüleyin/yönetin
3. **Points**: Vektörleri ve payload verilerini inceleyin
4. **Search**: Benzerlik aramaları yapın

## Embedding Boyutu Yapılandırması

Farklı embedding modelleri farklı boyutlar üretir:

| Model | Boyut | Ayar |
|-------|-------|------|
| text-embedding-3-small (Azure) | 1536 | Varsayılan |
| text-embedding-ada-002 (Azure) | 1536 | Varsayılan |
| nomic-embed-text (Ollama) | 768 | `EmbeddingDimension: 768` |
| mxbai-embed-large (Ollama) | 1024 | `EmbeddingDimension: 1024` |

Ollama ile `nomic-embed-text` kullanıyorsanız `appsettings.json`'da:

```json
{
  "VectorStore": {
    "EmbeddingDimension": 768
  }
}
```

## Cloud'a Deploy Etme

Cloud deploy için **Azure OpenAI** + **Qdrant Cloud** kullanılır (Ollama cloud'da çalışmaz).

### Ön Gereksinimler

1. **Qdrant Cloud** (ücretsiz 1GB): https://cloud.qdrant.io
   - Cluster oluşturun, URL ve API Key alın
2. **Azure OpenAI**: https://ai.azure.com
   - `gpt-4o` ve `text-embedding-3-small` deploy edin

### Railway ile Deploy

```bash
# 1. Railway CLI kur
npm install -g @railway/cli

# 2. Giriş yap
railway login

# 3. Proje oluştur ve deploy et
railway init
railway up
```

Sonra Railway dashboard'tan bu environment variable'ları ayarlayın:

| Değişken | Değer |
|----------|-------|
| `AiProvider__Type` | `AzureOpenAI` |
| `AiProvider__AzureOpenAI__Endpoint` | `https://YOUR-RESOURCE.openai.azure.com/` |
| `AiProvider__AzureOpenAI__ApiKey` | `your-api-key` |
| `VectorStore__QdrantEndpoint` | `https://xxx.cloud.qdrant.io:6334` |
| `VectorStore__ApiKey` | `your-qdrant-api-key` |
| `VectorStore__EmbeddingDimension` | `1536` |

### Render ile Deploy

1. Render.com'da "New Web Service" oluşturun
2. GitHub reposunu bağlayın
3. `render.yaml` otomatik algılanır
4. Environment variable'ları ayarlayın (yukarıdaki tablo)

### Ortam Değişkenleri Referansı

Tüm ayarlar `__` (çift alt çizgi) ile environment variable olarak geçirilebilir:

```bash
# Örnek: AI sağlayıcı değiştirme
AiProvider__Type=AzureOpenAI

# Örnek: Qdrant Cloud
VectorStore__QdrantEndpoint=https://xxx.cloud.qdrant.io:6334
VectorStore__ApiKey=your-key

# Örnek: Embedding boyutu
VectorStore__EmbeddingDimension=1536
```

## Swagger

Development modunda Swagger UI kullanılabilir:
http://localhost:5000/swagger
