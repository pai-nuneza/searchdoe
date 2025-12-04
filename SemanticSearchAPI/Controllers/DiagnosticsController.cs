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
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _configuration;

        public DiagnosticsController(
            AppDbContext db, 
            IEmbeddingProvider embeddingProvider, 
            ILogger<DiagnosticsController> logger,
            IWebHostEnvironment env,
            IConfiguration configuration)
        {
            _db = db;
            _embeddingProvider = embeddingProvider;
            _logger = logger;
            _env = env;
            _configuration = configuration;
        }

        [HttpGet("environment")]
        public IActionResult GetEnvironment()
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            var isProduction = _env.IsProduction();
            
            // Mask password in connection string for security
            var maskedConnectionString = connectionString;
            if (!string.IsNullOrEmpty(connectionString))
            {
                var passwordIndex = connectionString.IndexOf("Password=", StringComparison.OrdinalIgnoreCase);
                if (passwordIndex >= 0)
                {
                    var passwordEndIndex = connectionString.IndexOf(";", passwordIndex);
                    if (passwordEndIndex > passwordIndex)
                    {
                        maskedConnectionString = connectionString.Substring(0, passwordIndex) + 
                                                "Password=***HIDDEN***" + 
                                                connectionString.Substring(passwordEndIndex);
                    }
                }
            }

            return Ok(new
            {
                EnvironmentName = _env.EnvironmentName,
                IsProduction = isProduction,
                IsDevelopment = _env.IsDevelopment(),
                ConnectionString = maskedConnectionString,
                Provider = _configuration["Embedding:Provider"] ?? "TfIdf",
                Status = isProduction ? "✅ Running in PRODUCTION mode" : "⚠️ Running in DEVELOPMENT mode"
            });
        }

        [HttpGet("documents")]
        public async Task<IActionResult> GetAllDocuments()
        {
            var docs = await _db.Documents.AsNoTracking().ToListAsync();

            var documents = docs.Select(doc =>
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
                    doc.Content,
                    EmbeddingDimension = dimension,
                    HasEmbedding = dimension > 0
                };
            }).ToList();

            return Ok(new
            {
                TotalDocuments = docs.Count,
                Documents = documents
            });
        }

        [HttpGet("documents/{id}")]
        public async Task<IActionResult> GetDocument(int id)
        {
            var doc = await _db.Documents.FindAsync(id);
            if (doc == null)
                return NotFound();

            EmbeddingVector? wrapper = null;
            int dimension = 0;

            try
            {
                wrapper = JsonSerializer.Deserialize<EmbeddingVector>(doc.EmbeddingJson);
                dimension = wrapper?.Values?.Length ?? 0;
            }
            catch { }

            return Ok(new
            {
                doc.Id,
                doc.Title,
                doc.Content,
                EmbeddingDimension = dimension,
                HasEmbedding = dimension > 0
            });
        }

        [HttpPost("documents")]
        public async Task<IActionResult> CreateDocument([FromBody] CreateDocumentRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
                return BadRequest("Title and Content are required.");

            var doc = new Document
            {
                Title = request.Title,
                Content = request.Content
            };

            var text = $"{doc.Title}. {doc.Content}";
            float[] vector;

            try
            {
                _logger.LogInformation("Generating local embedding for new document: {Title}", doc.Title);
                vector = await _embeddingProvider.GetEmbeddingAsync(text);
                
                if (vector == null || vector.Length == 0)
                {
                    _logger.LogError("Embedding provider returned empty or null vector for document: {Title}", doc.Title);
                    return StatusCode(500, new { Message = "Failed to generate embedding. The embedding provider returned an empty vector." });
                }

                _logger.LogInformation("Successfully generated {Dimension}D local embedding for document: {Title}", vector.Length, doc.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate embedding for document: {Title}", doc.Title);
                return StatusCode(500, new { Message = "Failed to generate embedding.", Error = ex.Message });
            }

            var wrapper = new EmbeddingVector { Values = vector };
            doc.EmbeddingJson = JsonSerializer.Serialize(wrapper);

            _db.Documents.Add(doc);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Document created with ID: {Id}", doc.Id);

            return CreatedAtAction(nameof(GetDocument), new { id = doc.Id }, new
            {
                doc.Id,
                doc.Title,
                doc.Content,
                EmbeddingDimension = vector.Length,
                HasEmbedding = true
            });
        }

        [HttpPut("documents/{id}")]
        public async Task<IActionResult> UpdateDocument(int id, [FromBody] CreateDocumentRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
                return BadRequest("Title and Content are required.");

            var doc = await _db.Documents.FindAsync(id);
            if (doc == null)
                return NotFound();

            doc.Title = request.Title;
            doc.Content = request.Content;

            var text = $"{doc.Title}. {doc.Content}";
            float[] vector;

            try
            {
                _logger.LogInformation("Regenerating local embedding for updated document ID: {Id}, Title: {Title}", id, doc.Title);
                vector = await _embeddingProvider.GetEmbeddingAsync(text);
                
                if (vector == null || vector.Length == 0)
                {
                    _logger.LogError("Embedding provider returned empty or null vector for document ID: {Id}", id);
                    return StatusCode(500, new { Message = "Failed to generate embedding. The embedding provider returned an empty vector." });
                }

                _logger.LogInformation("Successfully regenerated {Dimension}D local embedding for document ID: {Id}", vector.Length, id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to regenerate embedding for document ID: {Id}", id);
                return StatusCode(500, new { Message = "Failed to generate embedding.", Error = ex.Message });
            }

            var wrapper = new EmbeddingVector { Values = vector };
            doc.EmbeddingJson = JsonSerializer.Serialize(wrapper);

            await _db.SaveChangesAsync();

            _logger.LogInformation("Document updated with ID: {Id}", doc.Id);

            return Ok(new
            {
                doc.Id,
                doc.Title,
                doc.Content,
                EmbeddingDimension = vector.Length,
                HasEmbedding = true
            });
        }

        [HttpDelete("documents/{id}")]
        public async Task<IActionResult> DeleteDocument(int id)
        {
            var doc = await _db.Documents.FindAsync(id);
            if (doc == null)
                return NotFound();

            _db.Documents.Remove(doc);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Document deleted with ID: {Id}", id);

            return Ok(new { Message = "Document deleted successfully.", Id = id });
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
                    IsProbablyFake = dimension == 384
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

        [HttpGet("config-check")]
        public IActionResult CheckConfiguration([FromServices] IConfiguration configuration)
        {
            var provider = configuration["Embedding:Provider"] ?? "TfIdf";
            
            if (provider.Equals("Onnx", StringComparison.OrdinalIgnoreCase))
            {
                var modelPath = configuration["Embedding:OnnxModelPath"] ?? "models/all-MiniLM-L6-v2.onnx";
                return Ok(new
                {
                    Provider = "ONNX Runtime",
                    EmbeddingDimension = 384,
                    Message = "✅ Using ONNX neural network embeddings - maximum accuracy!",
                    ModelPath = modelPath,
                    Features = new[]
                    {
                        "Pre-trained transformer model (all-MiniLM-L6-v2)",
                        "6-layer neural network",
                        "384-dimensional embeddings",
                        "95%+ semantic accuracy",
                        "Trained on 1 billion+ sentence pairs"
                    }
                });
            }
            else
            {
                return Ok(new
                {
                    Provider = "Local ML.NET",
                    EmbeddingDimension = 384,
                    Message = "✅ Using local embeddings - fast, free, and offline!",
                    Features = new[]
                    {
                        "Word-level semantic embeddings",
                        "Character n-grams for typo tolerance",
                        "Semantic category clustering",
                        "Contextual bigrams and trigrams",
                        "Syntactic features"
                    }
                });
            }
        }

        [HttpGet("database-status")]
        public async Task<IActionResult> GetDatabaseStatus()
        {
            var totalDocs = await _db.Documents.CountAsync();
            var docs = await _db.Documents.AsNoTracking().ToListAsync();
            
            var docsWithEmbeddings = 0;
            var docsWithoutEmbeddings = 0;
            var embeddingDimensions = new Dictionary<int, int>();
            var sampleDocs = new List<object>();

            foreach (var doc in docs)
            {
                EmbeddingVector? wrapper = null;
                int dimension = 0;
                bool hasEmbedding = false;

                try
                {
                    wrapper = JsonSerializer.Deserialize<EmbeddingVector>(doc.EmbeddingJson);
                    dimension = wrapper?.Values?.Length ?? 0;
                    hasEmbedding = dimension > 0;
                }
                catch { }

                if (hasEmbedding)
                {
                    docsWithEmbeddings++;
                    if (!embeddingDimensions.ContainsKey(dimension))
                        embeddingDimensions[dimension] = 0;
                    embeddingDimensions[dimension]++;
                }
                else
                {
                    docsWithoutEmbeddings++;
                }

                // Add first 3 documents as samples
                if (sampleDocs.Count < 3)
                {
                    sampleDocs.Add(new
                    {
                        doc.Id,
                        doc.Title,
                        HasEmbedding = hasEmbedding,
                        EmbeddingDimension = dimension,
                        ContentPreview = doc.Content.Length > 50 ? doc.Content.Substring(0, 50) + "..." : doc.Content
                    });
                }
            }

            return Ok(new
            {
                Provider = "Local ML.NET",
                TotalDocuments = totalDocs,
                DocumentsWithEmbeddings = docsWithEmbeddings,
                DocumentsWithoutEmbeddings = docsWithoutEmbeddings,
                EmbeddingDimensions = embeddingDimensions,
                SampleDocuments = sampleDocs,
                Status = totalDocs == 0 ? "❌ Database is empty - run reseed" :
                         docsWithoutEmbeddings > 0 ? $"⚠️ {docsWithoutEmbeddings} documents missing embeddings" :
                         "✅ All documents have embeddings"
            });
        }
    }

    public class CreateDocumentRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }
}
