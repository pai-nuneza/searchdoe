using System.Text.RegularExpressions;

namespace SearchDoe;

public sealed record SearchDocument(int Id, string Title, string Content);
public sealed record SearchHit(SearchDocument Document, float Score, int EmbeddingDimension);
public sealed record SearchComparison(IReadOnlyList<SearchHit> Keyword, IReadOnlyList<SearchHit> Vector);

public static class SearchRanking
{
    private static readonly Regex WordPattern = new(@"[\p{L}\p{Nd}]+", RegexOptions.NonBacktracking);
    private static readonly HashSet<string> CommonQueryWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "and", "are", "at", "be", "by", "can", "do", "for", "from", "how", "i", "in",
        "is", "it", "my", "of", "on", "or", "the", "to", "too", "was", "what", "with", "you"
    };

    public static IReadOnlyList<SearchHit> RankKeywords(IEnumerable<SearchDocument> documents, string query, int topK)
    {
        var terms = GetWords(query).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (terms.Count == 0)
            return [];

        return TopResults(documents.Select(document =>
        {
            var matches = GetWords($"{document.Title} {document.Content}")
                .Where(terms.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            return new SearchHit(document, (float)matches / terms.Count, 0);
        }), topK);
    }

    public static IReadOnlyList<SearchHit> RankVectors(
        IEnumerable<(SearchDocument Document, float[] Vector)> documents,
        float[] query, int topK, CancellationToken cancellationToken = default)
    {
        ValidateVector(query);

        var results = new List<SearchHit>();
        foreach (var (document, vector) in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (vector.Length == query.Length)
                results.Add(new SearchHit(document, CosineSimilarity(query, vector), vector.Length));
        }

        return TopResults(results, topK);
    }

    public static IReadOnlyList<SearchHit> RankLocal(
        IEnumerable<(SearchDocument Document, float[] Vector)> documents,
        string query, float[] queryVector, int topK, CancellationToken cancellationToken = default)
    {
        ValidateVector(queryVector);
        var terms = GetWords(query).Where(term => !CommonQueryWords.Contains(term))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (terms.Length == 0)
            return [];

        var results = new List<(SearchHit Hit, int Matched, int Exact)>();
        foreach (var (document, vector) in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (vector.Length != queryVector.Length)
                continue;

            var words = GetWords($"{document.Title} {document.Content}").ToHashSet(StringComparer.OrdinalIgnoreCase);
            var exact = terms.Count(words.Contains);
            var related = terms.Count(term => !words.Contains(term) && words.Any(word => IsCloseWord(term, word)));
            if (exact + related > 0)
            {
                var hit = new SearchHit(document, CosineSimilarity(queryVector, vector), vector.Length);
                results.Add((hit, exact + related, exact));
            }
        }

        return results.OrderByDescending(result => result.Matched)
            .ThenByDescending(result => result.Exact)
            .ThenByDescending(result => result.Hit.Score)
            .ThenBy(result => result.Hit.Document.Id)
            .Take(topK)
            .Select(result => result.Hit)
            .ToArray();
    }

    private static bool IsCloseWord(string term, string word)
    {
        if (term.Length < 4 || !term.All(char.IsLetter) || !word.All(char.IsLetter))
            return false;

        if (word.EndsWith(term, StringComparison.OrdinalIgnoreCase)
            || word.EndsWith(term + "s", StringComparison.OrdinalIgnoreCase)
            || word.EndsWith(term + "es", StringComparison.OrdinalIgnoreCase)
            || term.Equals(word + "s", StringComparison.OrdinalIgnoreCase)
            || term.Equals(word + "es", StringComparison.OrdinalIgnoreCase))
            return true;

        if (term.Length < 5 || term.Length > 32)
            return false;

        var limit = term.Length >= 9 ? 2 : 1;
        return Math.Abs(term.Length - word.Length) <= limit && EditDistance(term, word) <= limit;
    }

    private static int EditDistance(string left, string right)
    {
        Span<int> twoRowsBack = stackalloc int[right.Length + 1];
        Span<int> previous = stackalloc int[right.Length + 1];
        Span<int> current = stackalloc int[right.Length + 1];
        for (var column = 0; column <= right.Length; column++)
            previous[column] = column;

        for (var row = 1; row <= left.Length; row++)
        {
            current[0] = row;
            for (var column = 1; column <= right.Length; column++)
            {
                var mismatch = SameLetter(left[row - 1], right[column - 1]) ? 0 : 1;
                var distance = Math.Min(
                    Math.Min(previous[column] + 1, current[column - 1] + 1),
                    previous[column - 1] + mismatch);
                if (row > 1 && column > 1 && SameLetter(left[row - 1], right[column - 2])
                    && SameLetter(left[row - 2], right[column - 1]))
                    distance = Math.Min(distance, twoRowsBack[column - 2] + 1);
                current[column] = distance;
            }

            var swap = twoRowsBack;
            twoRowsBack = previous;
            previous = current;
            current = swap;
        }

        return previous[right.Length];
    }

    private static bool SameLetter(char left, char right) => char.ToUpperInvariant(left) == char.ToUpperInvariant(right);

    private static void ValidateVector(float[] query)
    {
        if (query.Length == 0 || query.Any(value => !float.IsFinite(value)))
            throw new ArgumentException("The query vector must contain finite values.", nameof(query));
    }

    private static IEnumerable<string> GetWords(string text) =>
        WordPattern.Matches(text).Select(match => match.Value);

    private static IReadOnlyList<SearchHit> TopResults(IEnumerable<SearchHit> results, int topK) =>
        results.Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Document.Id)
            .Take(topK)
            .ToArray();

    private static float CosineSimilarity(float[] left, float[] right)
    {
        double dot = 0, leftNorm = 0, rightNorm = 0;
        for (var i = 0; i < left.Length; i++)
        {
            dot += (double)left[i] * right[i];
            leftNorm += (double)left[i] * left[i];
            rightNorm += (double)right[i] * right[i];
        }

        if (leftNorm == 0 || rightNorm == 0 || !double.IsFinite(dot) || !double.IsFinite(rightNorm))
            return 0;

        return (float)Math.Clamp(dot / Math.Sqrt(leftNorm * rightNorm), -1, 1);
    }
}
