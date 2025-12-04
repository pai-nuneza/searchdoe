using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.Text;
using System.Text.Json;

namespace SemanticSearchAPI.Embedding
{
    /// <summary>
    /// ML.NET-based embedding provider using text featurization.
    /// Converts text into semantic vectors using ML.NET's TF-IDF and n-gram features.
    /// Loads training data from training-data.json for easy customization.
    /// </summary>
    public class AdvancedLocalEmbeddingProvider : IEmbeddingProvider
    {
        private readonly ILogger<AdvancedLocalEmbeddingProvider> _logger;
        private readonly MLContext _mlContext;
        private ITransformer? _model;
        private PredictionEngine<TextInput, TextFeatures>? _predictionEngine;
        private const int EmbeddingDimension = 384;
        private bool _isInitialized = false;
        private readonly object _initLock = new object();

        public AdvancedLocalEmbeddingProvider(ILogger<AdvancedLocalEmbeddingProvider> logger)
        {
            _logger = logger;
            _mlContext = new MLContext(seed: 42);
            _logger.LogInformation("ML.NET TF-IDF EmbeddingProvider created (will initialize on first use)");
        }

        public Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            // Lazy initialization with training data
            if (!_isInitialized)
            {
                lock (_initLock)
                {
                    if (!_isInitialized)
                    {
                        InitializeWithTrainingData();
                        _isInitialized = true;
                    }
                }
            }

            try
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogWarning("Empty text provided, returning zero embedding");
                    return Task.FromResult(new float[EmbeddingDimension]);
                }

                var input = new TextInput { Text = text };
                var prediction = _predictionEngine!.Predict(input);
                
                // Resize to exactly 384 dimensions
                var embedding = new float[EmbeddingDimension];
                int sourceLength = Math.Min(prediction.Features.Length, EmbeddingDimension);
                Array.Copy(prediction.Features, embedding, sourceLength);
                
                // Normalize the embedding
                NormalizeVector(embedding);
                
                _logger.LogDebug("Generated {Dimension}D embedding for: '{Preview}'", 
                    embedding.Length, 
                    text.Length > 50 ? text[..50] + "..." : text);
                
                return Task.FromResult(embedding);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate embedding for text");
                throw;
            }
        }

        private void InitializeWithTrainingData()
        {
            _logger.LogInformation("Initializing ML.NET pipeline...");

            // Load training data from JSON file
            var trainingData = LoadTrainingDataFromJson();
            
            _logger.LogInformation("Loaded {Count} training samples from training-data.json", trainingData.Count);

            // Build the ML.NET pipeline
            var pipeline = _mlContext.Transforms.Text.FeaturizeText(
                outputColumnName: "Features",
                options: new TextFeaturizingEstimator.Options
                {
                    CaseMode = TextNormalizingEstimator.CaseMode.Lower,
                    KeepDiacritics = false,
                    KeepPunctuations = false,
                    KeepNumbers = true,
                    OutputTokensColumnName = "Tokens",
                    StopWordsRemoverOptions = new StopWordsRemovingEstimator.Options(),
                    CharFeatureExtractor = new WordBagEstimator.Options
                    {
                        NgramLength = 3,
                        UseAllLengths = true,
                        Weighting = NgramExtractingEstimator.WeightingCriteria.TfIdf,
                        MaximumNgramsCount = new[] { 10000 }
                    },
                    WordFeatureExtractor = new WordBagEstimator.Options
                    {
                        NgramLength = 2,
                        UseAllLengths = true,
                        Weighting = NgramExtractingEstimator.WeightingCriteria.TfIdf,
                        MaximumNgramsCount = new[] { 10000 }
                    }
                },
                "Text");

            // Fit on training data to build vocabulary and IDF weights
            var dataView = _mlContext.Data.LoadFromEnumerable(trainingData);
            _model = pipeline.Fit(dataView);
            _predictionEngine = _mlContext.Model.CreatePredictionEngine<TextInput, TextFeatures>(_model);

            _logger.LogInformation("✅ ML.NET model initialized with {Dimension}D embeddings", EmbeddingDimension);
        }

        private List<TextInput> LoadTrainingDataFromJson()
        {
            var trainingDataList = new List<TextInput>();
            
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
                var trainingDataRoot = JsonSerializer.Deserialize<TrainingDataRoot>(jsonContent);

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
                            trainingDataList.Add(new TextInput { Text = sample });
                        }
                    }
                }

                _logger.LogInformation("Loaded {CategoryCount} categories from training-data.json", 
                    trainingDataRoot.TrainingData.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading training-data.json, using fallback data");
                return GetFallbackTrainingData();
            }

            return trainingDataList.Count > 0 ? trainingDataList : GetFallbackTrainingData();
        }

        private List<TextInput> GetFallbackTrainingData()
        {
            // Minimal fallback data in case JSON file is missing
            return new List<TextInput>
            {
                new TextInput { Text = "movie film cinema actor director character plot story" },
                new TextInput { Text = "superhero hero villain power Marvel DC Avengers" },
                new TextInput { Text = "family children kids animated Disney Pixar cartoon" },
                new TextInput { Text = "programming code software API database web development" },
                new TextInput { Text = "machine learning AI model training data prediction" }
            };
        }

        private void NormalizeVector(float[] vector)
        {
            var norm = (float)Math.Sqrt(vector.Sum(x => x * x));
            if (norm > 0)
            {
                for (int i = 0; i < vector.Length; i++)
                {
                    vector[i] /= norm;
                }
            }
        }

        // JSON structure classes
        private class TrainingDataRoot
        {
            public List<TrainingDataCategory> TrainingData { get; set; } = new();
        }

        private class TrainingDataCategory
        {
            public string Category { get; set; } = string.Empty;
            public List<string> Samples { get; set; } = new();
        }

        public class TextInput
        {
            public string Text { get; set; } = string.Empty;
        }

        public class TextFeatures
        {
            [VectorType]
            public float[] Features { get; set; } = Array.Empty<float>();
        }
    }
}
