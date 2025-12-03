namespace SemanticSearchAPI.Embedding
{
    public class FakeEmbedding
    {
        public static float[] CreateEmbedding(string text, int size = 384)
        {
            var values = new float[size];
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words)
            {
                int hash = Math.Abs(word.GetHashCode());
                int index = hash % size;
                values[index] += 1f;
            }

            // Normalize
            var length = MathF.Sqrt(values.Sum(v => v * v));
            if (length > 0)
            {
                for (int i = 0; i < size; i++)
                    values[i] /= length;
            }

            return values;
        }
    }
}
