namespace SemanticSearchAPI.Embedding
{
    public class EmbeddingOptions
    {
        /// <summary>
        /// Auto uses the local ONNX files when present, otherwise it uses TF-IDF.
        /// </summary>
        public string Provider { get; set; } = "Auto";
        
        /// <summary>
        /// Path to the ONNX model. Its matching vocab.txt goes in the same directory.
        /// </summary>
        public string OnnxModelPath { get; set; } = "embedding-models/all-MiniLM-L6-v2.onnx";

        /// <summary>Minimum cosine similarity for results retrieved from ONNX embeddings.</summary>
        public float OnnxMinimumSimilarity { get; set; } = 0.30f;
    }
}
