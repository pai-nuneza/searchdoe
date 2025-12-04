using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;
using System.Text.Json;

namespace SemanticSearchAPI.Controllers
{

    public class SearchRequest
    {
        public string Query { get; set; } = string.Empty;
        public int TopK { get; set; } = 5;
    }

    public class SearchResultDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public float Score { get; set; }
        public int EmbeddingDimension { get; set; }
    }


    [ApiController]
    [Route("api/[controller]")]
    public class SearchController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IEmbeddingProvider _embeddingProvider;
        private readonly ILogger<SearchController> _logger;

        public SearchController(AppDbContext db, IEmbeddingProvider embeddingProvider, ILogger<SearchController> logger)
        {
            _db = db;
            _embeddingProvider = embeddingProvider;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<List<SearchResultDto>>> Search([FromBody] SearchRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
                return BadRequest("Query is required.");

            float[] queryVector;
            
            try
            {
                queryVector = await _embeddingProvider.GetEmbeddingAsync(request.Query);
                
                if (queryVector == null || queryVector.Length == 0)
                {
                    _logger.LogError("Embedding provider returned empty or null vector for search query: {Query}", request.Query);
                    return StatusCode(500, new { Message = "Failed to generate embedding for search query. The embedding provider returned an empty vector." });
                }
                
                _logger.LogInformation("Query embedding dimension: {Dimension}", queryVector.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate embedding for search query: {Query}", request.Query);
                return StatusCode(500, new { Message = "Failed to generate embedding for search query.", Error = ex.Message });
            }

            var docs = await _db.Documents.AsNoTracking().ToListAsync();

            _logger.LogInformation("Found {Count} documents in database", docs.Count);

            var results = new List<SearchResultDto>();

            foreach (var doc in docs)
            {
                EmbeddingVector? wrapper = null;
                
                try
                {
                    wrapper = JsonSerializer.Deserialize<EmbeddingVector>(doc.EmbeddingJson);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to deserialize embedding for document ID: {Id}", doc.Id);
                    continue;
                }
                
                if (wrapper?.Values == null || wrapper.Values.Length == 0)
                {
                    _logger.LogWarning("Document ID {Id} has no valid embedding, skipping from search results", doc.Id);
                    continue;
                }

                var score = CosineSimilarity(queryVector, wrapper.Values);

                _logger.LogDebug("Document ID {Id} ('{Title}'): Score = {Score}", doc.Id, doc.Title, score);

                results.Add(new SearchResultDto
                {
                    Id = doc.Id,
                    Title = doc.Title,
                    Content = doc.Content,
                    Score = score,
                    EmbeddingDimension = wrapper.Values.Length
                });
            }

            _logger.LogInformation("Processed {Count} documents with valid embeddings", results.Count);

            var topResults = results
                .OrderByDescending(r => r.Score)
                .Take(request.TopK)
                .ToList();

            _logger.LogInformation("Returning {Count} results. Top score: {TopScore}", topResults.Count, topResults.FirstOrDefault()?.Score ?? 0);

            return Ok(topResults);
        }

        private static float CosineSimilarity(float[] a, float[] b)
        {
            if (a.Length != b.Length) return 0f;

            float dot = 0, normA = 0, normB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                normA += a[i] * a[i];
                normB += b[i] * b[i];
            }

            if (normA == 0 || normB == 0) return 0f;

            return dot / (MathF.Sqrt(normA) * MathF.Sqrt(normB));
        }
    }
}
