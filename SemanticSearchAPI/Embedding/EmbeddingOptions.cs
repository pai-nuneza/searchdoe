namespace SemanticSearchAPI.Embedding
{
    public class EmbeddingOptions
    {
        /// <summary>
        /// Embedding provider type: "TfIdf" or "Onnx"
        /// </summary>
        public string Provider { get; set; } = "TfIdf";
        
        /// <summary>
        /// Path to ONNX model file (only used when Provider = "Onnx")
        /// </summary>
        public string OnnxModelPath { get; set; } = "models/all-MiniLM-L6-v2.onnx";
    }
}
