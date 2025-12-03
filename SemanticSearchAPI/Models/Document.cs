namespace SemanticSearchAPI.Models
{
    public class Document
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;

        // Stores embedding as JSON string (float[])
        public string EmbeddingJson { get; set; } = string.Empty;
    }
}
