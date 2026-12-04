using AiToolkit.Contracts;
using OpenAI.Embeddings;

namespace AiToolkit.Providers.OpenAI;

/// <summary>
/// <see cref="IEmbeddingService"/> implementation for OpenAI, using the Embeddings API.
/// </summary>
/// <remarks>
/// The model is given by the <see cref="EmbeddingClient"/>, so one service always uses one model.
/// Supported models are listed in <see cref="OpenAiModels.EmbeddingModels"/>.
/// </remarks>
public class OpenAiEmbeddingService : IEmbeddingService
{
    /// <summary>
    /// The most texts sent in one request. OpenAI allows up to 2048 inputs per request,
    /// but also limits the total number of tokens, so a smaller batch is safer for long chunks.
    /// </summary>
    public const int MaxBatchSize = 256;

    private readonly EmbeddingClient _client;

    /// <summary>
    /// Creates a service that sends requests through the given client.
    /// </summary>
    /// <param name="client">
    /// An authenticated OpenAI embedding client for one model, for example
    /// <c>new EmbeddingClient(OpenAiModels.TextEmbedding3Small, apiKey)</c>.
    /// Create it once and reuse it for the lifetime of the application.
    /// </param>
    /// <exception cref="ArgumentException">The client's model is not a supported embedding model.</exception>
    public OpenAiEmbeddingService(EmbeddingClient client)
    {
        var model = OpenAiModels.FindEmbeddingModel(client.Model)
            ?? throw new ArgumentException(
                $"Unknown OpenAI embedding model '{client.Model}'. See OpenAiModels.EmbeddingModels for supported models.",
                nameof(client));

        _client = client;
        Model = model.Id;
        Dimensions = model.Dimensions;
    }

    /// <inheritdoc/>
    public string Model { get; }

    /// <inheritdoc/>
    public int Dimensions { get; }

    /// <inheritdoc/>
    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("The text cannot be empty.", nameof(text));

        OpenAIEmbedding embedding = await _client.GenerateEmbeddingAsync(text, cancellationToken: ct);
        return embedding.ToFloats().ToArray();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct = default)
    {
        for (int i = 0; i < texts.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(texts[i]))
                throw new ArgumentException($"Text number {i} is empty.", nameof(texts));
        }

        var result = new List<float[]>(texts.Count);

        // Send the texts in batches, and keep the order so result[i] belongs to texts[i]
        foreach (string[] batch in texts.Chunk(MaxBatchSize))
        {
            OpenAIEmbeddingCollection embeddings = await _client.GenerateEmbeddingsAsync(batch, cancellationToken: ct);

            foreach (OpenAIEmbedding embedding in embeddings.OrderBy(e => e.Index))
                result.Add(embedding.ToFloats().ToArray());
        }

        return result;
    }
}
