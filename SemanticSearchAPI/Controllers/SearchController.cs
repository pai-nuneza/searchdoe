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

            var queryVector = await _embeddingProvider.GetEmbeddingAsync(request.Query);
            _logger.LogInformation("Query embedding dimension: {Dimension}", queryVector.Length);

            var docs = await _db.Documents.AsNoTracking().ToListAsync();

            var results = new List<SearchResultDto>();

            foreach (var doc in docs)
            {
                var wrapper = JsonSerializer.Deserialize<EmbeddingVector>(doc.EmbeddingJson);
                if (wrapper?.Values == null || wrapper.Values.Length == 0)
                    continue;

                var score = CosineSimilarity(queryVector, wrapper.Values);

                results.Add(new SearchResultDto
                {
                    Id = doc.Id,
                    Title = doc.Title,
                    Content = doc.Content,
                    Score = score,
                    EmbeddingDimension = wrapper.Values.Length
                });
            }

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
