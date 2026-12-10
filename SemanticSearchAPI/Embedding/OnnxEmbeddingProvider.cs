using System.Security.Cryptography;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;
using OnnxSessionOptions = Microsoft.ML.OnnxRuntime.SessionOptions;

namespace SemanticSearchAPI.Embedding;

/// <summary>Runs an all-MiniLM-L6-v2 export and pools its token embeddings locally.</summary>
public sealed class OnnxEmbeddingProvider : IEmbeddingProvider, IDisposable
{
    private const int MaxSequenceLength = 256;
    private const int EmbeddingDimension = 384;
    private const string OutputName = "last_hidden_state";
    private readonly BertTokenizer _tokenizer;
    private readonly InferenceSession _session;
    private readonly bool _usesTokenTypeIds;

    public OnnxEmbeddingProvider(ILogger<OnnxEmbeddingProvider> logger, string modelPath, float minimumSimilarity)
    {
        var vocabularyPath = Path.Combine(Path.GetDirectoryName(modelPath)!, "vocab.txt");
        if (!File.Exists(modelPath))
            throw new FileNotFoundException($"ONNX model file not found: {modelPath}", modelPath);
        if (!File.Exists(vocabularyPath))
            throw new FileNotFoundException($"Place the model's vocab.txt next to {modelPath}.", vocabularyPath);

        if (!float.IsFinite(minimumSimilarity) || minimumSimilarity is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(minimumSimilarity), "Similarity must be in [0, 1].");

        MinimumSimilarity = minimumSimilarity;
        ModelId = $"minilm-v2:{Fingerprint(modelPath)}:{Fingerprint(vocabularyPath)}";
        _tokenizer = BertTokenizer.Create(vocabularyPath, new BertOptions
        {
            LowerCaseBeforeTokenization = true,
            RemoveNonSpacingMarks = true
        });

        using var options = new OnnxSessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
        _session = new InferenceSession(modelPath, options);
        if (!_session.InputMetadata.ContainsKey("input_ids") ||
            !_session.InputMetadata.ContainsKey("attention_mask") ||
            !_session.OutputMetadata.ContainsKey(OutputName))
        {
            _session.Dispose();
            throw new InvalidOperationException("The model must expose input_ids, attention_mask, and last_hidden_state.");
        }

        _usesTokenTypeIds = _session.InputMetadata.ContainsKey("token_type_ids");
        logger.LogInformation("Loaded local MiniLM sentence embeddings from {ModelPath}", modelPath);
    }

    public string ModelId { get; }
    public float MinimumSimilarity { get; }

    public Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(new float[EmbeddingDimension]);

        var tokens = _tokenizer.EncodeToIds(text, MaxSequenceLength, true, out _, out _);
        var shape = new[] { 1, tokens.Count };
        var inputIds = new DenseTensor<long>(tokens.Select(token => (long)token).ToArray(), shape);
        // Every token is real because each text is sent as one unpadded sequence.
        var mask = new DenseTensor<long>(Enumerable.Repeat(1L, tokens.Count).ToArray(), shape);
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
            NamedOnnxValue.CreateFromTensor("attention_mask", mask)
        };
        if (_usesTokenTypeIds)
            inputs.Add(NamedOnnxValue.CreateFromTensor("token_type_ids", new DenseTensor<long>(shape)));

        using var outputs = _session.Run(inputs, new[] { OutputName });
        cancellationToken.ThrowIfCancellationRequested();
        var hidden = outputs.Single().AsTensor<float>();
        if (hidden.Rank != 3 || hidden.Dimensions[0] != 1 || hidden.Dimensions[1] != tokens.Count ||
            hidden.Dimensions[2] != EmbeddingDimension)
            throw new InvalidOperationException("The model did not produce the expected 384-dimensional token embeddings.");

        var values = hidden.ToArray();
        var embedding = new float[EmbeddingDimension];
        for (var token = 0; token < tokens.Count; token++)
        {
            for (var dimension = 0; dimension < embedding.Length; dimension++)
                embedding[dimension] += values[token * embedding.Length + dimension];
        }

        // L2-normalizing the sum gives the same vector as normalizing the mean.
        var norm = MathF.Sqrt(embedding.Sum(value => value * value));
        if (norm > 0)
        {
            for (var dimension = 0; dimension < embedding.Length; dimension++)
                embedding[dimension] /= norm;
        }

        return Task.FromResult(embedding);
    }

    private static string Fingerprint(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }

    public void Dispose() => _session.Dispose();
}
