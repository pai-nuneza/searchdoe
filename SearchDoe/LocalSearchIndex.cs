namespace SearchDoe;

/// <summary>A read-only in-memory index for comparing exact keyword and TF-IDF vector ranking.</summary>
public sealed class LocalSearchIndex
{
    private readonly SearchDocument[] _documents;
    private readonly TfIdfEncoder? _encoder;
    private readonly (SearchDocument Document, float[] Vector)[] _vectors = [];

    public LocalSearchIndex(IEnumerable<SearchDocument> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        _documents = documents.OrderBy(document => document.Id).ToArray();
        if (_documents.Select(document => document.Id).Distinct().Count() != _documents.Length)
            throw new ArgumentException("Document IDs must be unique.", nameof(documents));

        if (_documents.Length == 0)
            return;

        var texts = _documents.Select(document => $"{document.Title}. {document.Content}").ToArray();
        // ML.NET needs a word feature even when all corpus terms are punctuation or stop words.
        _encoder = new TfIdfEncoder(texts.Append("querykilnfeatureseed"));
        _vectors = _documents.Select((document, index) => (document, _encoder.Encode(texts[index]))).ToArray();
    }

    public SearchComparison Compare(string query, int topK = 5, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(topK);
        cancellationToken.ThrowIfCancellationRequested();

        if (_encoder is null)
            return new SearchComparison([], []);

        return new SearchComparison(
            SearchRanking.RankKeywords(_documents, query, topK),
            SearchRanking.RankLocal(_vectors, query, _encoder.Encode(query.Trim(), cancellationToken), topK, cancellationToken));
    }
}
