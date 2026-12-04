namespace AiToolkit.Contracts;

/// <summary>
/// Turns text into embeddings: vectors of numbers that describe the meaning of the text.
/// </summary>
/// <remarks>
/// Texts with similar meaning get vectors that point in almost the same direction, even when
/// they share no words. Compare two embeddings with <see cref="Embeddings.VectorMath.CosineSimilarity"/>.
/// <para>
/// The service is bound to one model for its whole lifetime. Embeddings from different models
/// cannot be compared, so the same service must be used both when documents are indexed
/// and when a question is searched for.
/// </para>
/// </remarks>
public interface IEmbeddingService
{
    /// <summary>The provider's model ID, for example <c>"text-embedding-3-small"</c>.</summary>
    string Model { get; }

    /// <summary>
    /// The number of values in each embedding, for example 1536.
    /// A vector column in a database must have the same size.
    /// </summary>
    int Dimensions { get; }

    /// <summary>Creates the embedding for one text.</summary>
    /// <param name="text">The text to embed. Cannot be empty.</param>
    /// <param name="ct">Token used to cancel the request.</param>
    /// <returns>The embedding, with <see cref="Dimensions"/> values.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or whitespace.</exception>
    Task<float[]> EmbedAsync(string text, CancellationToken ct = default);

    /// <summary>Creates embeddings for many texts, sending them in as few requests as possible.</summary>
    /// <remarks>Use this when indexing documents. It is much faster and cheaper than one call per text.</remarks>
    /// <param name="texts">The texts to embed. None of them can be empty.</param>
    /// <param name="ct">Token used to cancel the requests.</param>
    /// <returns>One embedding per text, in the same order as <paramref name="texts"/>.</returns>
    /// <exception cref="ArgumentException">One of the texts is empty or whitespace.</exception>
    Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct = default);
}
