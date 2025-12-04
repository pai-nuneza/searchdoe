# Quick Test Script - Run these commands to diagnose search issues

## Step 1: Check if app is running
Open browser to: http://localhost:5000 or https://localhost:7000

## Step 2: Open Browser Developer Tools
Press F12 in your browser

## Step 3: Run these API tests in order

### Test A: Check Database Status
```
URL: GET http://localhost:5000/api/diagnostics/database-status
```

**Expected:**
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

**If you get 0 documents ? GO TO STEP 4 (RESEED)**

---

### Test B: Check API Key Configuration
```
URL: GET http://localhost:5000/api/diagnostics/config-check
```

**Expected:**
```json
{
  "apiKeyConfigured": true,
  "apiKeyPrefix": "hf_fvScmfwQ...",
  "modelUrl": "https://api-inference.huggingface.co/models/sentence-transformers/all-MiniLM-L6-v2",
  "message": "? API Key is configured"
}
```

**If apiKeyConfigured: false ? RESTART THE APP**

---

### Test C: Test Search API Directly
```
URL: POST http://localhost:5000/api/search
Content-Type: application/json

{
  "query": "Iron Man",
  "topK": 5
}
```

**Expected Response (Array of Results):**
```json
[
  {
    "id": 10,
    "title": "Iron Man (2008 movie)",
    "content": "A Marvel Studios film...",
    "score": 0.8765,
    "embeddingDimension": 384
  },
  {
    "id": 11,
    "title": "Tony Stark character bio",
    "content": "Tony Stark is a genius...",
    "score": 0.8234,
    "embeddingDimension": 384
  }
]
```

**Common Error Responses:**

? **Empty Array `[]`** = Database has documents but no matches
- This usually means embeddings are missing or fake
- GO TO STEP 4 (RESEED)

? **500 Error** = Embedding generation failed
- Check error message
- Usually means Hugging Face API issue

---

## Step 4: RESEED DATABASE (Most Common Fix)

### Option A: Via UI
1. Go to http://localhost:5000/diagnostics.html
2. Scroll to "Database Management"
3. Click "Reseed Database" button
4. Wait 5-10 seconds for completion

### Option B: Via API
```
URL: POST http://localhost:5000/api/diagnostics/reseed
```

**Expected Response:**
```json
{
  "message": "Database reseeded successfully."
}
```

**Check Console Logs:**
```
info: Seeding finished: 23 documents added. 23 with real embeddings, 0 with fake embeddings.
```

? **If you see "23 with real embeddings" = SUCCESS!**
? **If you see "23 with fake embeddings" = API KEY NOT WORKING**

---

## Step 5: Test Search Again

### Via Browser UI
1. Go to http://localhost:5000/
2. Type "Iron Man" in search box
3. Click Search
4. Open F12 Console and look for logs:
   ```
   Response status: 200
   Response ok: true
   Search results: [Array of 5 items]
   Results count: 5
   ```

### What You Should See:
- 5 results about Iron Man, Marvel movies
- Scores between 0.5 - 0.9
- All embeddings show 384D

---

## Troubleshooting Different Scenarios

### Scenario 1: "No results found" in UI
**Check Browser Console (F12):**

**If you see:**
```
Response status: 200
Search results: []
Results count: 0
```
**Fix:** Database has no documents or no embeddings ? RESEED

**If you see:**
```
Response status: 500
Error response: { message: "Failed to generate embedding..." }
```
**Fix:** Hugging Face API issue ? Check API key, internet connection

---

### Scenario 2: Search Returns Results but All Scores Are Low (<0.3)
**Cause:** Documents have fake embeddings, not real Hugging Face embeddings

**Fix:** 
1. Check database-status endpoint
2. Reseed database
3. Verify seeding logs show "real embeddings"

---

### Scenario 3: API Key Not Working After Restart
**Verify User Secrets:**
```bash
dotnet user-secrets list --project SemanticSearchAPI
```

**Should show:**
```
Embedding:Remote:ApiKey = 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
```

**If not set:**
```bash
dotnet user-secrets set "Embedding:Remote:ApiKey" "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" --project SemanticSearchAPI
```

**Then:**
1. Stop app (Shift+F5)
2. Rebuild (Ctrl+Shift+B)
3. Start app (F5)
4. Check config-check endpoint again

---

## Using the Updated Search UI

The search page now has a **Database Status** indicator at the top:

?? **Green Alert** = "23 documents with embeddings ready to search"
- Everything is working! You can search.

?? **Yellow Alert** = "Documents missing embeddings"
- Click the link to reseed

?? **Red Alert** = "Database is empty"
- Click the link to reseed

---

## Console Logging

The updated UI now logs everything to browser console. 

**To see logs:**
1. Press F12
2. Go to Console tab
3. Search for something
4. You'll see:
   - Request details
   - Response status
   - Parsed data
   - Result count
   - Any errors

**Example Good Logs:**
```
Response status: 200
Response ok: true
Search results: Array(5)
  0: {id: 10, title: "Iron Man (2008 movie)", content: "...", score: 0.876, embeddingDimension: 384}
  1: {id: 11, title: "Tony Stark character bio", content: "...", score: 0.823, embeddingDimension: 384}
  ...
Results count: 5
```

**Example Bad Logs:**
```
Response status: 200
Search results: []
Results count: 0
No results found or invalid data format: []
```
This means database is empty or embeddings are missing.

---

## Expected Search Results

### Query: "Iron Man"
Top results should be:
1. Iron Man (2008 movie) - ~0.85-0.90
2. Tony Stark character bio - ~0.80-0.85
3. Iron Man suits and technology - ~0.75-0.80
4. Avengers team summary - ~0.60-0.70
5. Marvel Studios overview - ~0.55-0.65

### Query: "animated family films"
Top results should be:
1. Finding Nemo (family movie) - ~0.80-0.85
2. Toy Story (family movie) - ~0.75-0.80
3. The Lion King - ~0.70-0.75

### Query: "billionaire superhero with armor"
Top results should be:
1. Tony Stark character bio - ~0.75-0.82
2. Iron Man (2008 movie) - ~0.70-0.78
3. Iron Man suits and technology - ~0.65-0.75

If you're NOT seeing these kinds of results, the embeddings are fake/missing.

---

## Summary of Changes Made

### Updated Files:
1. **index.html (Search UI)**
   - ? Added database status indicator on page load
   - ? Better error messages with troubleshooting tips
   - ? Console logging for all API calls
   - ? Better handling of empty results

### New Diagnostic Endpoints:
1. **GET /api/diagnostics/database-status**
   - Shows document count, embedding status, sample data

2. **GET /api/diagnostics/config-check**
   - Shows if API key is configured

### What to Do NOW:

1. **Stop your app** (Shift+F5)
2. **Start it again** (F5)
3. **Open browser to** http://localhost:5000/
4. **Look at the status indicator** at the top
5. **If it's RED/YELLOW** ? Click the link to diagnostics and reseed
6. **If it's GREEN** ? Try searching!
7. **Press F12** to see console logs

The status indicator will tell you immediately if something is wrong! ??
