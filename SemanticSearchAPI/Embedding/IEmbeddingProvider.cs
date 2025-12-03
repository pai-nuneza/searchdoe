namespace SemanticSearchAPI.Embedding
{
    public interface IEmbeddingProvider
    {
        Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    }
}



