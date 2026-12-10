using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SearchDoe;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;

namespace SemanticSearchAPI.Controllers;

public class SearchRequest
{
    [Required, StringLength(500)]
    public string Query { get; set; } = string.Empty;

    [Range(1, 100)]
    public int TopK { get; set; } = 5;
}

public record SearchResultDto(int Id, string Title, string Content, float Score, int EmbeddingDimension);

[ApiController]
[Route("api/[controller]")]
public class SearchController(
    AppDbContext db,
    IEmbeddingProvider embeddingProvider,
    ILogger<SearchController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<List<SearchResultDto>>> Search(SearchRequest request, CancellationToken cancellationToken)
    {
        var docs = await db.Documents.AsNoTracking().ToListAsync(cancellationToken);
        try
        {
            return Ok(await RankVectorsAsync(docs, request, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Vector search failed");
            return Problem("Vector search failed.");
        }
    }

    [HttpPost("compare")]
    public async Task<IActionResult> Compare(SearchRequest request, CancellationToken cancellationToken)
    {
        var docs = await db.Documents.AsNoTracking().ToListAsync(cancellationToken);
        try
        {
            var vector = await RankVectorsAsync(docs, request, cancellationToken);
            var keyword = SearchRanking.RankKeywords(docs.Select(ToSearchDocument), request.Query, request.TopK)
                .Select(ToResultDto);

            return Ok(new { keyword, vector });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Search comparison failed");
            return Problem("Search comparison failed.");
        }
    }

    private async Task<List<SearchResultDto>> RankVectorsAsync(
        List<Document> docs, SearchRequest request, CancellationToken cancellationToken)
    {
        var query = await embeddingProvider.GetEmbeddingAsync(request.Query.Trim(), cancellationToken);
        var modelId = embeddingProvider.ModelId;
        var vectors = new List<(SearchDocument Document, float[] Vector)>(docs.Count);
        foreach (var doc in docs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var vector = EmbeddingVector.ReadCurrent(doc.EmbeddingJson, modelId)
                ?? await embeddingProvider.GetEmbeddingAsync($"{doc.Title}. {doc.Content}", cancellationToken);
            vectors.Add((ToSearchDocument(doc), vector));
        }

        var wordMatches = SearchRanking.RankLocal(vectors, request.Query, query, request.TopK, cancellationToken);
        if (embeddingProvider is OnnxEmbeddingProvider onnx)
        {
            var semanticMatches = SearchRanking.RankVectors(vectors, query, request.TopK, cancellationToken)
                .Where(hit => hit.Score >= onnx.MinimumSimilarity);
            return semanticMatches.Concat(wordMatches)
                .DistinctBy(hit => hit.Document.Id)
                .Take(request.TopK)
                .Select(ToResultDto)
                .ToList();
        }

        return wordMatches.Select(ToResultDto).ToList();
    }

    private static SearchDocument ToSearchDocument(Document doc) => new(doc.Id, doc.Title, doc.Content);

    private static SearchResultDto ToResultDto(SearchHit hit) =>
        new(hit.Document.Id, hit.Document.Title, hit.Document.Content, hit.Score, hit.EmbeddingDimension);
}
