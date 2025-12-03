# Semantic Search API

A .NET 8 Web API demonstrating **semantic search** using vector embeddings from Hugging Face's free inference API. Search documents by meaning rather than exact keyword matches.

## ?? What This Project Does

This API allows you to search through text documents using **semantic similarity** instead of traditional keyword matching. For example:
- Search for "billionaire superhero" and find documents about Iron Man/Tony Stark
- Search for "animated ocean movie" and find Finding Nemo
- Search for "fruits" and find documents about apples and bananas

The API converts text into numerical vectors (embeddings) using a machine learning model, then finds similar documents by comparing vector similarity.

## ??? Architecture

```
???????????????????
?   Frontend      ?  Simple HTML/JS test UI
?  (wwwroot/)     ?
???????????????????
         ?
    ????????????????????????????????????????????
    ?   ASP.NET Core Web API (.NET 8)         ?
    ?                                          ?
    ?  ????????????????   ????????????????????
    ?  ? Controllers  ?   ? Diagnostics     ??
    ?  ? - Search     ?   ? - Check embeddings??
    ?  ? - Diagnostics?   ? - Reseed        ??
    ?  ????????????????   ????????????????????
    ?         ?                                ?
    ?  ????????????????????????????????????????
    ?  ?  IEmbeddingProvider                 ??
    ?  ?  - RemoteEmbeddingProvider          ??
    ?  ?    (calls Hugging Face API)         ??
    ?  ?  - FakeEmbedding (fallback)         ??
    ?  ????????????????????????????????????????
    ?         ?                                ?
    ?  ????????????????????????????????????????
    ?  ?  Entity Framework Core + SQL Server ??
    ?  ?  - Documents table                  ??
    ?  ?  - Embeddings stored as JSON        ??
    ?  ????????????????????????????????????????
    ????????????????????????????????????????????
                     ?
                     ? HTTP POST
                     ?
         ?????????????????????????????
         ?  Hugging Face Inference   ?
         ?  sentence-transformers/   ?
         ?  all-MiniLM-L6-v2         ?
         ?  (Free tier)              ?
         ?????????????????????????????
```

## ?? Key Components

### 1. **Embedding Provider** (`Embedding/RemoteEmbeddingProvider.cs`)
- Calls Hugging Face's free inference API to convert text ? 384-dimensional vectors
- Uses `sentence-transformers/all-MiniLM-L6-v2` model (384 dimensions)
- Implements retry logic (3 attempts) for transient failures
- Falls back to fake embeddings if remote API is unavailable

### 2. **Data Seeder** (`Data/DataSeeder.cs`)
- Automatically seeds 23 sample documents on first run:
  - Technical docs (ASP.NET Core, EF Core)
  - Family movies (Toy Story, Finding Nemo, The Lion King)
  - Marvel movies (Iron Man, Avengers, Thor, Captain America)
  - DC movies (Superman, Batman)
  - Simple concepts (fruits, pets, colors, sports)
- Generates embeddings for all documents using the embedding provider

### 3. **Search Controller** (`Controllers/SearchController.cs`)
- Accepts a query string and `topK` parameter
- Converts query to embedding vector
- Computes **cosine similarity** between query vector and all document vectors
- Returns top-K most similar documents ranked by score

### 4. **Diagnostics Controller** (`Controllers/DiagnosticsController.cs`)
- `/api/diagnostics/embeddings` - Check if documents have real or fake embeddings
- `/api/diagnostics/reseed` - Delete and regenerate all embeddings
- `/api/diagnostics/test-embedding` - Test the Hugging Face API connection

### 5. **Frontend** (`wwwroot/index.html`)
- Simple HTML/JS interface for testing searches
- Diagnostic tools to verify embeddings and reseed database

## ?? Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (LocalDB or Express)
- Hugging Face account (free)

### Setup

1. **Clone the repository**
   ```bash
   git clone <your-repo-url>
   cd SemanticSearchAPI
   ```

2. **Get a Hugging Face API token**
   - Create account at https://huggingface.co/join
   - Go to Settings ? Access Tokens: https://huggingface.co/settings/tokens
   - Create a new token with `read` scope
   - Copy the token (starts with `hf_...`)

3. **Configure the API token**

   **Option A: User Secrets (Recommended for development)**
   ```bash
   cd SemanticSearchAPI
   dotnet user-secrets init
   dotnet user-secrets set "Embedding:Remote:ApiKey" "YOUR_HF_TOKEN_HERE"
   ```

   **Option B: Environment Variable**
   ```bash
   # Windows PowerShell
   setx Embedding__Remote__ApiKey "YOUR_HF_TOKEN_HERE"

   # Linux/macOS
   export Embedding__Remote__ApiKey="YOUR_HF_TOKEN_HERE"
   ```

   **Option C: appsettings.json (Demo only - don't commit!)**
   ```json
   {
     "Embedding": {
       "Remote": {
         "ApiKey": "YOUR_HF_TOKEN_HERE",
         "ModelUrl": "https://api-inference.huggingface.co/models/sentence-transformers/all-MiniLM-L6-v2"
       }
     }
   }
   ```

4. **Update database connection string** (if needed)
   
   Edit `appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SemanticSearchDb;Trusted_Connection=True;TrustServerCertificate=True;"
     }
   }
   ```

5. **Run the application**
   ```bash
   dotnet build
   dotnet run
   ```

6. **Open the frontend**
   
   Navigate to `https://localhost:5001/` (or the URL shown in console)

## ?? Usage

### Search via Frontend
1. Open `https://localhost:5001/`
2. Enter a query like "billionaire superhero" or "animated ocean movie"
3. Set Top K (number of results)
4. Click **Search**

### Search via API
```bash
POST /api/search
Content-Type: application/json

{
  "query": "billionaire superhero",
  "topK": 5
}
```

**Response:**
```json
[
  {
    "id": 10,
    "title": "Tony Stark character bio",
    "content": "Tony Stark is a genius billionaire who creates advanced powered armor suits...",
    "score": 0.8234,
    "embeddingDimension": 384
  },
  ...
]
```

### Diagnostics

**Check Embeddings:**
```bash
GET /api/diagnostics/embeddings
```

**Reseed Database:**
```bash
POST /api/diagnostics/reseed
```

**Test Embedding API:**
```bash
POST /api/diagnostics/test-embedding
Content-Type: application/json

"test input text"
```

## ?? Example Queries

Try these queries to see semantic search in action:

| Query | Expected Results |
|-------|-----------------|
| "billionaire superhero" | Iron Man, Tony Stark |
| "animated ocean movie" | Finding Nemo |
| "god of thunder" | Thor |
| "web framework" | ASP.NET Core |
| "database ORM" | Entity Framework Core |
| "kids movie about toys" | Toy Story |
| "team of superheroes" | Avengers |

## ?? How Semantic Search Works

1. **Indexing (Seeding)**
   - Each document is converted to a 384-dimensional vector using the ML model
   - Vectors are stored as JSON in the database

2. **Query Processing**
   - User query is converted to the same 384-dimensional vector space
   - API computes cosine similarity between query vector and all document vectors
   - Cosine similarity ranges from -1 (opposite) to 1 (identical)

3. **Ranking**
   - Documents are sorted by similarity score (highest first)
   - Top-K results are returned

**Cosine Similarity Formula:**
```
similarity = (A · B) / (||A|| × ||B||)
```

## ?? Configuration

### Embedding Options (`appsettings.json`)
```json
{
  "Embedding": {
    "Remote": {
      "ApiKey": "",  // Set via user-secrets or env var
      "ModelUrl": "https://api-inference.huggingface.co/models/sentence-transformers/all-MiniLM-L6-v2"
    }
  }
}
```

### Alternative Models

You can use other Hugging Face models by changing `ModelUrl`:
- `sentence-transformers/all-mpnet-base-v2` (768-dim, higher quality)
- `sentence-transformers/paraphrase-MiniLM-L6-v2` (384-dim)
- `BAAI/bge-small-en-v1.5` (384-dim)

?? **Important:** If you change models, update `FakeEmbedding.cs` default size to match the new dimension and reseed the database.

## ?? Troubleshooting

### Issue: Search returns wrong results
**Cause:** Documents may have fake embeddings (remote API failed during seeding)

**Solution:**
1. Check logs for "falling back to fake embedding"
2. Click **Check Embeddings** in frontend to verify dimensions
3. Click **Reseed Database** to regenerate embeddings
4. Ensure your HF token is valid and has quota remaining

### Issue: "Model is currently loading"
**Cause:** Hugging Face models "cold start" when not used recently

**Solution:**
- Wait 30-60 seconds and try again
- The provider automatically retries 3 times with backoff

### Issue: Rate limiting
**Cause:** Free tier has rate limits (typically ~1000 requests/hour)

**Solution:**
- Wait and retry
- Reduce seeding frequency
- Consider Hugging Face paid tier

## ?? Database Schema

**Documents Table:**
```sql
CREATE TABLE Documents (
    Id INT PRIMARY KEY IDENTITY,
    Title NVARCHAR(200) NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    EmbeddingJson NVARCHAR(MAX) NOT NULL  -- JSON: {"Values": [0.123, ...]}
)
```

## ??? Tech Stack

- **Backend:** ASP.NET Core 8.0 Web API
- **Database:** SQL Server (Entity Framework Core)
- **ML Model:** Hugging Face sentence-transformers/all-MiniLM-L6-v2
- **Frontend:** Vanilla HTML/CSS/JavaScript
- **Architecture:** Clean Architecture with dependency injection

## ?? License

This is a demo project for educational purposes.

## ?? Contributing

This is a demo project, but feel free to fork and experiment!

## ?? Learn More

- [Hugging Face Inference API](https://huggingface.co/docs/api-inference/index)
- [Sentence Transformers](https://www.sbert.net/)
- [Cosine Similarity](https://en.wikipedia.org/wiki/Cosine_similarity)
- [Vector Embeddings](https://www.pinecone.io/learn/vector-embeddings/)

## ?? Important Notes

- **Security:** Never commit API tokens to source control. Use user-secrets, environment variables, or a secrets manager.
- **Performance:** This demo loads all documents into memory for search. For production, use a vector database (Pinecone, Weaviate, Qdrant, pgvector).
- **Scalability:** Hugging Face free tier has rate limits. For production, consider self-hosting models or paid tiers.
- **Accuracy:** Fake embeddings (fallback) produce poor search results. Always verify embeddings are from the real model.

---

**Made with ?? using .NET 8 and Hugging Face**