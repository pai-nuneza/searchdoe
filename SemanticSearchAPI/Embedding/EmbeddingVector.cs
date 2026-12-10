using System.Text.Json;

namespace SemanticSearchAPI.Embedding
{
    public class EmbeddingVector
    {
        public string? ModelId { get; set; }
        public float[] Values { get; set; } = Array.Empty<float>();

        public static string Serialize(string modelId, float[] values)
        {
            if (values.Length == 0 || values.Any(value => !float.IsFinite(value)))
                throw new InvalidOperationException("The embedding provider returned an invalid vector.");

            return JsonSerializer.Serialize(new EmbeddingVector { ModelId = modelId, Values = values });
        }

        public static float[]? ReadCurrent(string json, string modelId)
        {
            try
            {
                var vector = JsonSerializer.Deserialize<EmbeddingVector>(json);
                return vector?.ModelId == modelId && vector.Values is { Length: > 0 } values
                    && values.All(float.IsFinite) ? values : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
