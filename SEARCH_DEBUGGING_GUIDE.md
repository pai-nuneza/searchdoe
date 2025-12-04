# Search Debugging Guide - No Results Found

## Quick Diagnostic Steps

### Step 1: Check if Database Has Documents

**Navigate to:**
```
GET http://localhost:5000/api/diagnostics/database-status
```

**Or via Swagger:**
```
https://localhost:7000/swagger
? Diagnostics ? GET /api/diagnostics/database-status
```

**What to look for:**

? **Good Response:**
```json
{
  "totalDocuments": 23,
  "documentsWithEmbeddings": 23,
  "documentsWithoutEmbeddings": 0,
  "embeddingDimensions": {
    "384": 23
  },
  "status": "? All documents have embeddings"
}
```

? **Problem - Empty Database:**
```json
{
  "totalDocuments": 0,
  "status": "? Database is empty - run reseed"
}
```
**Fix:** Run reseed endpoint

? **Problem - Missing Embeddings:**
```json
{
  "totalDocuments": 23,
  "documentsWithEmbeddings": 0,
  "documentsWithoutEmbeddings": 23,
  "status": "?? 23 documents missing embeddings"
}
```
**Fix:** Run reseed endpoint

---

### Step 2: Reseed Database with Real Embeddings

**Navigate to:**
```
POST http://localhost:5000/api/diagnostics/reseed
```

**Or via Swagger:**
```
https://localhost:7000/swagger
? Diagnostics ? POST /api/diagnostics/reseed
```

**Expected behavior:**
- Takes 2-10 seconds (depending on API speed)
- Should create 23 documents
- Each document should get a 384-dimension embedding from Hugging Face

**Check logs for:**
```
info: SemanticSearchAPI.Data.DataSeeder[0]
      Starting data seeding...
info: SemanticSearchAPI.Data.DataSeeder[0]
      Generating Hugging Face embedding for: What is semantic search?
info: SemanticSearchAPI.Embedding.RemoteEmbeddingProvider[0]
      Calling Hugging Face API (attempt 1/3)...
info: SemanticSearchAPI.Embedding.RemoteEmbeddingProvider[0]
      Successfully parsed 384D embedding from Hugging Face
info: SemanticSearchAPI.Data.DataSeeder[0]
      Successfully generated 384D Hugging Face embedding for: What is semantic search?
...
info: SemanticSearchAPI.Data.DataSeeder[0]
      Seeding finished: 23 documents added. 23 with real embeddings, 0 with fake embeddings.
```

?? **If you see fake embeddings:**
```
warn: SemanticSearchAPI.Data.DataSeeder[0]
      Warning: 23 documents were seeded with fake embeddings.
```
This means Hugging Face API is not working - check config-check endpoint.

---

### Step 3: Verify API Key Configuration

**Navigate to:**
```
GET http://localhost:5000/api/diagnostics/config-check
```

**Expected response:**
```json
{
  "apiKeyConfigured": true,
  "apiKeyPrefix": "hf_fvScmfwQ...",
  "modelUrl": "https://api-inference.huggingface.co/models/sentence-transformers/all-MiniLM-L6-v2",
  "message": "? API Key is configured"
}
```

If `apiKeyConfigured: false`, the app didn't pick up your user secrets.

---

### Step 4: Test Embedding Generation

**Navigate to:**
```
POST http://localhost:5000/api/diagnostics/test-embedding
Content-Type: application/json

"Iron Man movie"
```

**Expected response:**
```json
{
  "text": "Iron Man movie",
  "embeddingDimension": 384,
  "firstFewValues": [0.123, -0.456, 0.789, ...],
  "success": true
}
```

? **If you get an error:**
Check the error message - it will tell you what's wrong with Hugging Face API.

---

### Step 5: Check Application Logs

Look for these key log messages:

**On Startup:**
```
info: SemanticSearchAPI.Embedding.RemoteEmbeddingProvider[0]
      RemoteEmbeddingProvider initialized. API Key configured: True, Prefix: hf_fvScmfw..., Model URL: https://...
info: SemanticSearchAPI.Embedding.RemoteEmbeddingProvider[0]
      HttpClient Authorization header present: True
```

**During Search:**
```
info: SemanticSearchAPI.Controllers.SearchController[0]
      Query embedding dimension: 384
info: SemanticSearchAPI.Controllers.SearchController[0]
      Found 23 documents in database
info: SemanticSearchAPI.Controllers.SearchController[0]
      Processed 23 documents with valid embeddings
info: SemanticSearchAPI.Controllers.SearchController[0]
      Returning 5 results. Top score: 0.85
```

---

## Common Issues & Fixes

### Issue 1: Database is Empty
**Symptom:** Search returns 0 results, database-status shows 0 documents

**Fix:**
```
POST http://localhost:5000/api/diagnostics/reseed
```

---

### Issue 2: Documents Have Fake Embeddings
**Symptom:** 
- database-status shows documents exist
- Search returns 0 results or irrelevant results
- Embedding dimension might be random (not 384)

**Root Cause:** Hugging Face API failed during seeding, fell back to fake embeddings

**Fix:**
1. Check API key: `GET /api/diagnostics/config-check`
2. If API key is missing, restart app (it needs to pick up user secrets)
3. Reseed: `POST /api/diagnostics/reseed`

---

### Issue 3: Search Query Embedding Failed
**Symptom:** Search returns 500 error

**Check logs for:**
```
error: SemanticSearchAPI.Controllers.SearchController[0]
      Failed to generate embedding for search query: Iron Man
```

**Fix:**
- Check internet connection
- Verify API key configuration
- Check if Hugging Face is down: https://status.huggingface.co/

---

### Issue 4: Dimension Mismatch
**Symptom:** All documents return score 0

**Check:**
- Query embedding dimension
- Document embedding dimensions

They must match! Both should be 384 for the all-MiniLM-L6-v2 model.

**Fix:**
```
POST /api/diagnostics/reseed
```

---

## Manual Testing Steps

### Test 1: Simple Search
```
POST http://localhost:5000/api/search
Content-Type: application/json

{
  "query": "Iron Man",
  "topK": 5
}
```

**Expected results (if using sample data):**
1. "Iron Man (2008 movie)" - High score (~0.8-0.9)
2. "Tony Stark character bio" - High score (~0.7-0.8)
3. "Iron Man suits and technology" - Medium score (~0.6-0.7)
4. "Marvel Studios overview" - Lower score (~0.5-0.6)
5. "The Avengers (2012 movie)" - Lower score (~0.4-0.5)

### Test 2: Semantic Search
```
POST http://localhost:5000/api/search
Content-Type: application/json

{
  "query": "billionaire superhero with armor",
  "topK": 3
}
```

**Expected results:**
1. "Tony Stark character bio" - Should match even without exact words!
2. "Iron Man (2008 movie)"
3. "Iron Man suits and technology"

### Test 3: Different Topic
```
POST http://localhost:5000/api/search
Content-Type: application/json

{
  "query": "animated family films",
  "topK": 3
}
```

**Expected results:**
1. "Finding Nemo (family movie)"
2. "Toy Story (family movie)"
3. "The Lion King"

---

## Debugging Checklist

Run through this checklist in order:

- [ ] **Step 1:** Check database-status
  - Total documents > 0?
  - All documents have embeddings?
  - Embedding dimension = 384?

- [ ] **Step 2:** If database empty or bad embeddings
  - Run reseed
  - Check logs during reseed
  - Verify "real embeddings" count matches total

- [ ] **Step 3:** Check config
  - API key configured?
  - Authorization header present on startup?

- [ ] **Step 4:** Test embedding generation
  - Does test-embedding work?
  - Returns 384D vector?

- [ ] **Step 5:** Try search
  - Check logs for query embedding dimension
  - Check logs for documents found count
  - Check logs for top score

---

## Understanding Search Scores

**Cosine Similarity Scores (0.0 to 1.0):**
- **0.9 - 1.0:** Almost identical meaning
- **0.7 - 0.9:** Very similar, highly relevant
- **0.5 - 0.7:** Moderately similar, somewhat relevant
- **0.3 - 0.5:** Loosely related
- **0.0 - 0.3:** Barely related or unrelated

**Why might all scores be low?**
1. Query and documents are genuinely unrelated
2. Embeddings are fake/random (check database-status)
3. Dimension mismatch (query: 384D, docs: different dimension)

---

## Quick Fix Script

If nothing is working, run these in order:

```bash
# 1. Verify user secrets
dotnet user-secrets list --project SemanticSearchAPI

# 2. Restart application (stop and start debug)

# 3. Check config
curl http://localhost:5000/api/diagnostics/config-check

# 4. Check database
curl http://localhost:5000/api/diagnostics/database-status

# 5. Reseed if needed
curl -X POST http://localhost:5000/api/diagnostics/reseed

# 6. Test embedding
curl -X POST http://localhost:5000/api/diagnostics/test-embedding \
  -H "Content-Type: application/json" \
  -d '"test text"'

# 7. Try search
curl -X POST http://localhost:5000/api/search \
  -H "Content-Type: application/json" \
  -d '{"query": "Iron Man", "topK": 5}'
```

---

## Next Steps

After going through this guide:

1. **If database-status shows empty:** Run reseed
2. **If config-check shows no API key:** Restart the application
3. **If reseed uses fake embeddings:** Check logs for Hugging Face errors
4. **If search still fails:** Share the output of database-status and the application logs

The most common issue is that the database needs to be reseeded with real Hugging Face embeddings!
