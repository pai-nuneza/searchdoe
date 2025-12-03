using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SemanticSearchAPI.Embedding;
using SemanticSearchAPI.Models;
using System.Text.Json;

namespace SemanticSearchAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DiagnosticsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IEmbeddingProvider _embeddingProvider;
        private readonly ILogger<DiagnosticsController> _logger;

        public DiagnosticsController(AppDbContext db, IEmbeddingProvider embeddingProvider, ILogger<DiagnosticsController> logger)
        {
            _db = db;
            _embeddingProvider = embeddingProvider;
            _logger = logger;
        }

        [HttpGet("embeddings")]
        public async Task<IActionResult> GetEmbeddingInfo()
        {
            var docs = await _db.Documents.AsNoTracking().ToListAsync();

            var info = docs.Select(doc =>
            {
                EmbeddingVector? wrapper = null;
                int dimension = 0;

                try
                {
                    wrapper = JsonSerializer.Deserialize<EmbeddingVector>(doc.EmbeddingJson);
                    dimension = wrapper?.Values?.Length ?? 0;
                }
                catch { }

                return new
                {
                    doc.Id,
                    doc.Title,
                    EmbeddingDimension = dimension,
                    HasEmbedding = dimension > 0,
                    IsProbablyFake = dimension == 384 // Fake embeddings are sparse; real ones are dense
                };
            }).ToList();

            return Ok(new
            {
                TotalDocuments = docs.Count,
                DocumentsWithEmbeddings = info.Count(d => d.HasEmbedding),
                Documents = info
            });
        }

        [HttpPost("reseed")]
        public async Task<IActionResult> Reseed()
        {
            _logger.LogInformation("Manual reseed requested. Clearing existing documents...");

            // Clear all documents
            _db.Documents.RemoveRange(_db.Documents);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Re-seeding database...");

            var seederLogger = HttpContext.RequestServices.GetRequiredService<ILogger<SemanticSearchAPI.Data.DataSeeder>>();
            await Data.DataSeeder.SeedAsync(_db, _embeddingProvider, seederLogger);

            _logger.LogInformation("Reseed complete.");

            return Ok(new { Message = "Database reseeded successfully." });
        }

        [HttpPost("test-embedding")]
        public async Task<IActionResult> TestEmbedding([FromBody] string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return BadRequest("Text is required.");

            try
            {
                var vector = await _embeddingProvider.GetEmbeddingAsync(text);

                return Ok(new
                {
                    Text = text,
                    EmbeddingDimension = vector.Length,
                    FirstFewValues = vector.Take(10).ToArray(),
                    Success = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get test embedding.");
                return StatusCode(500, new { Message = "Failed to get embedding", Error = ex.Message });
            }
        }
    }
}
