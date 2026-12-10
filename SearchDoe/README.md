# SearchDoe

SearchDoe is a local search library for .NET 8. It compares exact keyword matching with a local ranker that combines exact and close word matches with ML.NET TF-IDF vector similarity.

```csharp
using SearchDoe;

var index = new LocalSearchIndex(new[]
{
    new SearchDocument(1, "Finding Nemo", "An animated film about a clownfish searching the ocean for his son."),
    new SearchDocument(2, "Database setup", "Configure SQLite for a .NET application.")
});

var results = index.Compare("clownfsh", topK: 5);
Console.WriteLine(results.Vector.FirstOrDefault()?.Document.Title);
```

Build the index once for a corpus and reuse it across queries. Supply unique integer document IDs and construct a replacement index when the corpus changes. The preview trains and ranks in memory. The local ranker requires word-level evidence and uses vector similarity to break ties, so paraphrases with little lexical overlap can still miss.

To evaluate relevance, keep a set of real queries with their expected document IDs. Compare the ranked lists on that same set before switching ranking methods or updating the collection.
