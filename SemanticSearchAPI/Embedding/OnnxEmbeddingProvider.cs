using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Text.RegularExpressions;
using OnnxSessionOptions = Microsoft.ML.OnnxRuntime.SessionOptions;

namespace SemanticSearchAPI.Embedding
{
    /// <summary>
    /// ONNX-based embedding provider using pre-trained sentence-transformer models.
    /// Provides state-of-the-art semantic embeddings using neural networks.
    /// Requires an ONNX model file (e.g., all-MiniLM-L6-v2.onnx)
    /// </summary>
    public class OnnxEmbeddingProvider : IEmbeddingProvider, IDisposable
    {
        private readonly ILogger<OnnxEmbeddingProvider> _logger;
        private readonly InferenceSession _session;
        private readonly Dictionary<string, int> _vocabulary;
        private const int MaxSequenceLength = 128;
        private const int EmbeddingDimension = 384;
        private bool _disposed = false;

        public OnnxEmbeddingProvider(ILogger<OnnxEmbeddingProvider> logger, string modelPath)
        {
            _logger = logger;
            
            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException($"ONNX model file not found: {modelPath}");
            }

            try
            {
                _logger.LogInformation("Loading ONNX model from: {ModelPath}", modelPath);
                
                // Create ONNX Runtime session
                var sessionOptions = new OnnxSessionOptions
                {
                    EnableCpuMemArena = true,
                    EnableMemoryPattern = true,
                    GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
                };
                
                _session = new InferenceSession(modelPath, sessionOptions);
                _vocabulary = BuildSimpleVocabulary();
                
                _logger.LogInformation("✅ ONNX model loaded successfully with {Dimension}D embeddings", EmbeddingDimension);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ONNX model");
                throw;
            }
        }

        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("Empty text provided, returning zero embedding");
                return new float[EmbeddingDimension];
            }

            try
            {
                // Tokenize text
                var tokens = Tokenize(text);
                
                // Create input tensors
                var inputIds = CreateInputTensor(tokens);
                var attentionMask = CreateAttentionMask(tokens.Count);
                
                // Prepare ONNX inputs
                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
                    NamedOnnxValue.CreateFromTensor("attention_mask", attentionMask)
                };
                
                // Run inference
                using var results = await Task.Run(() => _session.Run(inputs), cancellationToken);
                
                // Extract embedding from output
                var output = results.First().AsEnumerable<float>().ToArray();
                
                // Normalize
                var embedding = NormalizeVector(output);
                
                _logger.LogDebug("Generated {Dimension}D ONNX embedding for text: '{Preview}'", 
                    embedding.Length, 
                    text.Length > 50 ? text[..50] + "..." : text);
                
                return embedding;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate ONNX embedding for text: {Text}", text);
                throw;
            }
        }

        private List<int> Tokenize(string text)
        {
            // Simple word-piece tokenization (for demonstration)
            // In production, use a proper BERT tokenizer
            text = text.ToLowerInvariant();
            
            var words = Regex.Split(text, @"\W+")
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .ToList();
            
            var tokens = new List<int> { 101 }; // [CLS] token
            
            foreach (var word in words.Take(MaxSequenceLength - 2))
            {
                if (_vocabulary.TryGetValue(word, out var tokenId))
                {
                    tokens.Add(tokenId);
                }
                else
                {
                    tokens.Add(100); // [UNK] token for unknown words
                }
            }
            
            tokens.Add(102); // [SEP] token
            
            // Pad to max length
            while (tokens.Count < MaxSequenceLength)
            {
                tokens.Add(0); // [PAD] token
            }
            
            return tokens.Take(MaxSequenceLength).ToList();
        }

        private DenseTensor<long> CreateInputTensor(List<int> tokens)
        {
            var inputIds = new long[1, MaxSequenceLength];
            for (int i = 0; i < tokens.Count; i++)
            {
                inputIds[0, i] = tokens[i];
            }
            
            return new DenseTensor<long>(inputIds.Cast<long>().ToArray(), new[] { 1, MaxSequenceLength });
        }

        private DenseTensor<long> CreateAttentionMask(int tokenCount)
        {
            var mask = new long[1, MaxSequenceLength];
            for (int i = 0; i < Math.Min(tokenCount, MaxSequenceLength); i++)
            {
                mask[0, i] = 1;
            }
            
            return new DenseTensor<long>(mask.Cast<long>().ToArray(), new[] { 1, MaxSequenceLength });
        }

        private float[] NormalizeVector(float[] vector)
        {
            var norm = (float)Math.Sqrt(vector.Sum(x => x * x));
            if (norm > 0)
            {
                for (int i = 0; i < vector.Length; i++)
                {
                    vector[i] /= norm;
                }
            }
            return vector;
        }

        private Dictionary<string, int> BuildSimpleVocabulary()
        {
            // Simplified vocabulary for demonstration
            // In production, load from vocab.txt file that comes with the ONNX model
            var vocab = new Dictionary<string, int>
            {
                ["[PAD]"] = 0,
                ["[UNK]"] = 100,
                ["[CLS]"] = 101,
                ["[SEP]"] = 102,
                
                // Common words (simplified - real vocab has 30k+ tokens)
                ["the"] = 1996,
                ["a"] = 1037,
                ["movie"] = 3185,
                ["film"] = 2143,
                ["marvel"] = 7608,
                ["iron"] = 3707,
                ["man"] = 2158,
                ["superhero"] = 25336,
                ["hero"] = 4231,
                ["family"] = 2155,
                ["animated"] = 7284,
                ["search"] = 3945,
                ["semantic"] = 24558,
                ["code"] = 2522,
                ["api"] = 17173,
                ["database"] = 2951
            };
            
            return vocab;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _session?.Dispose();
                _disposed = true;
            }
        }

        ~OnnxEmbeddingProvider()
        {
            Dispose();
        }
    }
}
