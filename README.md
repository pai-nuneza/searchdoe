# SearchDoe

> [!IMPORTANT]
> **Project on hold.** Active development is paused. The local demo, .NET SDK preview, and relevance benchmark are available to run from this repository.

SearchDoe adds typo-tolerant document search to the data your app already has. The first SDK preview runs locally in .NET. The ASP.NET Core demo shows one relevance-ranked list with highlights, and its benchmark measures how that ranking compares with exact keyword matching.

The project starts with a reproducible local baseline for search relevance. The goal is to measure how it compares with a dedicated search engine on the same corpus and queries, including ranking quality and response time. The sample benchmark covers the two local methods.

## Try the .NET package

Build the preview NuGet package from this repository with the .NET 8 SDK.

```sh
dotnet pack SearchDoe/SearchDoe.csproj -c Release
```

From your .NET 8 application directory, add SearchDoe and restore from the build output and NuGet.org. Replace `<repo>` with the path to your checkout.

```sh
dotnet add package SearchDoe --version 0.1.0-preview.3 --no-restore
dotnet restore --source "<repo>/SearchDoe/bin/Release" --source https://api.nuget.org/v3/index.json
```

The preview package builds locally. See the [C# quickstart](SearchDoe/README.md) for how to create an in-memory index and compare the results on your own documents.

## Run locally

Install a .NET 8 SDK, then run:

```sh
git clone https://github.com/pai-nuneza/SemanticSearchAPI.git
cd SemanticSearchAPI
dotnet run --project SemanticSearchAPI --launch-profile http
```

Open [the search demo](http://localhost:5156/) or [Swagger](http://localhost:5156/swagger). The app creates a SQLite file in the project directory and seeds 42 documents in a new database. The local demo needs no model download, API key, or database server. NuGet packages are restored on the first build.

Start with **billioinare**. The local ranker puts Tony Stark first on the bundled collection. Try **hero** to see highlighted matches in documents, including related forms such as **superhero**. Use **Records** to add or edit documents and see how the new text ranks.

For an existing SQL Server installation, supply its connection string with the `ConnectionStrings__DefaultConnection` environment variable. The app then uses its SQL Server migrations.

### Local semantic search

Place the [MiniLM ONNX model](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/blob/main/onnx/model.onnx) and its [vocabulary](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/blob/main/vocab.txt) in `SemanticSearchAPI/embedding-models`. Name the files `all-MiniLM-L6-v2.onnx` and `vocab.txt`. Restart the API so its `Auto` setting can load the model. Check `/api/diagnostics/config-check` for the active provider.

MiniLM encodes the query and the documents in your collection locally. With the bundled records, try `wealthy superhero` or `too many calls in a minute`. The ranker places semantic matches above the configured similarity threshold first, then fills remaining positions with word and typo matches. Tune `Embedding:OnnxMinimumSimilarity` with queries from your own collection. Set `Embedding:Provider` to `TfIdf` to compare with the word-based ranker.

## API

```http
POST /api/search
Content-Type: application/json

{
  "query": "database ORM",
  "topK": 5
}
```

This is the endpoint the browser demo uses. It returns the ranked results as an array. Each result has a document ID, title, content, cosine score, and embedding dimension. Queries accept up to 500 characters and `topK` accepts 1–100.

The benchmark uses `POST /api/search/compare` with the same request body. It returns `keyword` and `vector` arrays. Keyword results report overlap as the score and an embedding dimension of `0`.

## Ranking and evaluation

- **Keyword baseline.** Case-insensitive word matching scores each document by the fraction of distinct query words it contains.
- **Local ranking.** ML.NET builds TF-IDF word and character n-gram features from 99 bundled training samples and keeps 384 feature values. The ranker requires a matching query word, compound ending, simple plural, or close spelling. It sorts by the number of matching terms, then exact terms, then cosine similarity. Paraphrases with little lexical overlap can still fail.
- Both methods use document ID to break remaining ties. The vector result's score reports cosine similarity, so the local ranker can place stronger word matches ahead of a higher cosine score.

### Run the sample evaluation

Stop any running instance and start the app from the repository root with a separate SQLite file. The first run seeds the bundled collection into the evaluation file.

```powershell
dotnet run --project SemanticSearchAPI --launch-profile http -- --Embedding:Provider=TfIdf --Database:SqlitePath=semantic-search.db.eval
```

Open the demo and try `billionaire` and `billioinare` with a maximum of five results each. Then run the evaluation in a second PowerShell terminal from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Evaluate-Search.ps1 -AssertSmoke
```

The [judgments file](scripts/Search-Relevance.json) contains 29 queries covering exact terms, typos, natural wording, paraphrases, and requests outside the sample collection. The script reports **Hit@1**, **Hit@5**, and **MRR@5** for the 24 queries with relevant documents and shows results for the five out-of-scope queries. `-AssertSmoke` checks typo recovery for `clownfsh` and `billioinare`, as well as empty results for `breakfast` and `brekfast` on the bundled corpus.

| Method | Hit@1 | Hit@5 | MRR@5 |
| --- | ---: | ---: | ---: |
| Keyword overlap | 11 of 24 | 13 of 24 | 0.493 |
| ML.NET local ranking | 20 of 24 | 20 of 24 | 0.833 |

The local ranker put a relevant result first for all seven typo queries and returned empty lists for the five out-of-scope queries. Both methods missed all four paraphrases.

### How this relates to RAG

SearchDoe returns existing documents. An application could use those results as the retrieval step of retrieval-augmented generation (RAG), then give the documents to a language model to generate a grounded answer. [Microsoft's RAG overview](https://learn.microsoft.com/en-us/azure/foundry/concepts/retrieval-augmented-generation)

The app persists document vectors as JSON and ranks documents in memory. It refreshes vectors at startup when the active model differs from the stored model, keeping the original document text and IDs. Run the demo locally because document editing and reset routes are unauthenticated.
