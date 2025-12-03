using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text.Json;

namespace SemanticSearchAPI.Embedding
{
    public class RemoteEmbeddingProvider : IEmbeddingProvider
    {
        private readonly HttpClient _httpClient;
        private readonly RemoteEmbeddingOptions _options;
        private readonly ILogger<RemoteEmbeddingProvider> _logger;

        public RemoteEmbeddingProvider(HttpClient httpClient, IOptions<EmbeddingOptions> options, ILogger<RemoteEmbeddingProvider> logger)
        {
            _httpClient = httpClient;
            _options = options.Value.Remote;
            _logger = logger;
            // Authorization header is configured when registering the typed HttpClient in Program.cs
        }

        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            // If no remote model URL is configured, fall back to fake embedding
            if (string.IsNullOrWhiteSpace(_options.ModelUrl))
            {
                _logger.LogWarning("Remote model URL is not configured. Using fake embedding as fallback.");
                return FakeEmbedding.CreateEmbedding(text);
            }

            var payload = new { inputs = text };
            var attempts = 3;
            var delay = 500; // ms

            for (int attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    using var response = await _httpClient.PostAsJsonAsync(_options.ModelUrl, payload, cancellationToken);

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning("Embedding request failed with status {Status} on attempt {Attempt}.", response.StatusCode, attempt);

                        // Retry on 5xx or 429
                        if ((int)response.StatusCode >= 500 || response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                        {
                            if (attempt < attempts)
                            {
                                await Task.Delay(delay * attempt, cancellationToken);
                                continue;
                            }
                        }

                        // Non-retryable failure
                        _logger.LogWarning("Non-retryable failure when calling remote embedding API, falling back to fake embedding.");
                        return FakeEmbedding.CreateEmbedding(text);
                    }

                    var json = await response.Content.ReadAsStringAsync(cancellationToken);

                    // Try Hugging Face exact shape: often a flat array of numbers
                    try
                    {
                        var vec = JsonSerializer.Deserialize<float[]>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (vec != null && vec.Length > 0)
                            return vec;
                    }
                    catch { /* ignore and try next */ }

                    // Some endpoints return an object with an 'embedding' property
                    try
                    {
                        using var doc = JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("embedding", out var embProp) && embProp.ValueKind == JsonValueKind.Array)
                        {
                            var found = FindFirstFloatArray(embProp);
                            if (found != null && found.Length > 0)
                                return found;
                        }

                        // If response is an array of objects (e.g., HF sometimes wraps results), try to find first numeric array
                        var foundAny = FindFirstFloatArray(doc.RootElement);
                        if (foundAny != null && foundAny.Length > 0)
                            return foundAny;
                    }
                    catch (JsonException je)
                    {
                        _logger.LogWarning(je, "Failed to parse JSON from remote embedding response.");
                    }

                    _logger.LogWarning("Could not parse embedding from remote response, falling back to fake embedding.");
                    return FakeEmbedding.CreateEmbedding(text);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("Embedding request canceled.");
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error calling remote embedding API on attempt {Attempt}.", attempt);
                    if (attempt < attempts)
                    {
                        await Task.Delay(delay * attempt, cancellationToken);
                        continue;
                    }

                    _logger.LogWarning("All attempts failed. Falling back to fake embedding.");
                    return FakeEmbedding.CreateEmbedding(text);
                }
            }

            // Shouldn't reach here, but fall back
            return FakeEmbedding.CreateEmbedding(text);
        }

        private static float[]? FindFirstFloatArray(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Array:
                    // If it's an array of numbers, return it
                    if (element.GetArrayLength() > 0 && element.EnumerateArray().All(e => e.ValueKind == JsonValueKind.Number))
                    {
                        var list = element.EnumerateArray().Select(e => e.GetSingle()).ToArray();
                        return list;
                    }

                    // If it's an array of arrays, try first inner array
                    foreach (var child in element.EnumerateArray())
                    {
                        var found = FindFirstFloatArray(child);
                        if (found != null) return found;
                    }

                    break;
                case JsonValueKind.Object:
                    foreach (var prop in element.EnumerateObject())
                    {
                        var found = FindFirstFloatArray(prop.Value);
                        if (found != null) return found;
                    }
                    break;
            }

            return null;
        }
    }
}
