using SearchDoe;
using System.Security.Cryptography;
using System.Text.Json;

namespace SemanticSearchAPI.Embedding
{
    /// <summary>
    /// ML.NET-based embedding provider using text featurization.
    /// Converts text into vectors using ML.NET's TF-IDF and n-gram features.
    /// Loads training data from training-data.json for easy customization.
    /// </summary>
    public class AdvancedLocalEmbeddingProvider : IEmbeddingProvider
    {
        private readonly ILogger<AdvancedLocalEmbeddingProvider> _logger;
        private readonly Lazy<(string Id, TfIdfEncoder Encoder)> _model;
        private static readonly JsonSerializerOptions TrainingJson = new() { PropertyNameCaseInsensitive = true };
        public string ModelId => _model.Value.Id;

        public AdvancedLocalEmbeddingProvider(ILogger<AdvancedLocalEmbeddingProvider> logger)
        {
            _logger = logger;
            _model = new Lazy<(string, TfIdfEncoder)>(() =>
            {
                var trainingData = LoadTrainingDataFromJson();
                var fingerprint = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(trainingData));
                return ($"tfidf-v2:{Convert.ToHexString(fingerprint)}", new TfIdfEncoder(trainingData));
            });
        }

        public Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(text))
                return Task.FromResult(new float[TfIdfEncoder.Dimension]);

            return Task.FromResult(_model.Value.Encoder.Encode(text, cancellationToken));
        }

        private List<string> LoadTrainingDataFromJson()
        {
            var trainingDataList = new List<string>();
            
            try
            {
                // Look for training-data.json in the application directory
                var jsonPath = Path.Combine(AppContext.BaseDirectory, "training-data.json");
                
                if (!File.Exists(jsonPath))
                {
                    _logger.LogWarning("training-data.json not found at {Path}, using fallback data", jsonPath);
                    return GetFallbackTrainingData();
                }

                var jsonContent = File.ReadAllText(jsonPath);
                var trainingDataRoot = JsonSerializer.Deserialize<TrainingDataRoot>(jsonContent, TrainingJson);

                if (trainingDataRoot?.TrainingData == null)
                {
                    _logger.LogWarning("Invalid training-data.json format, using fallback data");
                    return GetFallbackTrainingData();
                }

                // Flatten all samples from all categories
                foreach (var category in trainingDataRoot.TrainingData)
                {
                    if (category.Samples != null)
                    {
                        foreach (var sample in category.Samples)
                        {
                            if (!string.IsNullOrWhiteSpace(sample))
                                trainingDataList.Add(sample);
                        }
                    }
                }

                if (trainingDataList.Count > 0)
                {
                    _logger.LogInformation("Loaded {SampleCount} ML.NET training samples from {CategoryCount} categories",
                        trainingDataList.Count, trainingDataRoot.TrainingData.Count);
                    return trainingDataList;
                }

                _logger.LogWarning("training-data.json has no training samples, using fallback data");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading training-data.json, using fallback data");
                return GetFallbackTrainingData();
            }

            return GetFallbackTrainingData();
        }

        private List<string> GetFallbackTrainingData()
        {
            // Minimal fallback data in case JSON file is missing
            return new List<string>
            {
                "movie film cinema actor director character plot story",
                "superhero hero villain power Marvel DC Avengers",
                "family children kids animated Disney Pixar cartoon",
                "programming code software API database web development",
                "machine learning AI model training data prediction"
            };
        }

        // JSON structure classes
        private class TrainingDataRoot
        {
            public List<TrainingDataCategory> TrainingData { get; set; } = new();
        }

        private class TrainingDataCategory
        {
            public List<string> Samples { get; set; } = new();
        }

    }
}
