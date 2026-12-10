namespace SemanticSearchAPI.Embedding
{
    public interface IEmbeddingProvider
    {
        string ModelId { get; }
        Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    }
}



