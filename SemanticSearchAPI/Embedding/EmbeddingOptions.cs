namespace SemanticSearchAPI.Embedding
{
    public class EmbeddingOptions
    {
        public RemoteEmbeddingOptions Remote { get; set; } = new();
    }

    public class RemoteEmbeddingOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string ModelUrl { get; set; } = string.Empty;
    }

}
