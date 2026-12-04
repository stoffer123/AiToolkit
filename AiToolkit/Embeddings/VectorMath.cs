namespace AiToolkit.Embeddings;

/// <summary>
/// Helpers for comparing embeddings.
/// </summary>
public static class VectorMath
{
    /// <summary>
    /// Measures how similar two embeddings are by the angle between them.
    /// </summary>
    /// <remarks>
    /// 1 means the same direction (same meaning), 0 means unrelated, and -1 means opposite.
    /// OpenAI embeddings have length 1, so for them this equals the dot product.
    /// A database such as pgvector computes the same thing as a distance: 1 - similarity.
    /// </remarks>
    /// <param name="a">The first embedding.</param>
    /// <param name="b">The second embedding. Must have the same length as <paramref name="a"/>.</param>
    /// <returns>A value between -1 and 1.</returns>
    /// <exception cref="ArgumentException">The embeddings have different lengths, or one of them is all zeros.</exception>
    public static double CosineSimilarity(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        if (a.Count != b.Count)
            throw new ArgumentException($"The embeddings have different lengths ({a.Count} and {b.Count}).");

        double dot = 0, lengthA = 0, lengthB = 0;
        for (int i = 0; i < a.Count; i++)
        {
            dot += a[i] * b[i];
            lengthA += a[i] * a[i];
            lengthB += b[i] * b[i];
        }

        if (lengthA == 0 || lengthB == 0)
            throw new ArgumentException("An embedding with only zeros has no direction.");

        return dot / (Math.Sqrt(lengthA) * Math.Sqrt(lengthB));
    }
}
