namespace AiToolkit.Contracts;

/// <summary>
/// Describes an embedding model supported by an <see cref="IEmbeddingService"/>.
/// </summary>
/// <param name="Id">The provider's model ID, for example <c>"text-embedding-3-small"</c>.</param>
/// <param name="Dimensions">The number of values in each embedding the model returns.</param>
public record EmbeddingModelInfo(string Id, int Dimensions);
