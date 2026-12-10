using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.Text;

namespace SearchDoe;

/// <summary>Fits and applies the same word and character features to every encoded text.</summary>
public sealed class TfIdfEncoder
{
    public const int Dimension = 384;

    private readonly PredictionEngine<TextInput, TextFeatures> _predictionEngine;
    private readonly object _predictionLock = new();

    public TfIdfEncoder(IEnumerable<string> trainingTexts)
    {
        var context = new MLContext(seed: 42);
        var pipeline = context.Transforms.Text.FeaturizeText(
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

        var data = context.Data.LoadFromEnumerable(trainingTexts.Select(text => new TextInput { Text = text }));
        var model = pipeline.Fit(data);
        _predictionEngine = context.Model.CreatePredictionEngine<TextInput, TextFeatures>(model);
    }

    public float[] Encode(string text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var embedding = new float[Dimension];
        if (string.IsNullOrWhiteSpace(text))
            return embedding;

        lock (_predictionLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var features = _predictionEngine.Predict(new TextInput { Text = text }).Features;
            Array.Copy(features, embedding, Math.Min(features.Length, embedding.Length));
        }

        var norm = MathF.Sqrt(embedding.Sum(value => value * value));
        if (norm > 0)
        {
            for (var i = 0; i < embedding.Length; i++)
                embedding[i] /= norm;
        }

        return embedding;
    }

    private sealed class TextInput
    {
        public string Text { get; set; } = string.Empty;
    }

    private sealed class TextFeatures
    {
        [VectorType]
        public float[] Features { get; set; } = Array.Empty<float>();
    }
}
