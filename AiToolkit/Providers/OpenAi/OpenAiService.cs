using AiToolkit.Contracts;
using OpenAI.Responses;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace AiToolkit.Providers.OpenAI;

/// <summary>
/// <see cref="IAiService"/> implementation for OpenAI, using the Responses API.
/// </summary>
/// <remarks>
/// Supported models and their capabilities are listed in <see cref="OpenAiModels"/>.
/// Requests are validated against the selected model before they are sent.
/// </remarks>
public class OpenAiService : IAiService
{
    /// <inheritdoc/>
    public IReadOnlyList<ModelInfo> SupportedModels => OpenAiModels.All;

    private readonly ResponsesClient _client;

    /// <summary>
    /// Creates a service that sends requests through the given client.
    /// </summary>
    /// <param name="client">
    /// An authenticated OpenAI Responses client. Create it once and reuse it
    /// for the lifetime of the application.
    /// </param>
    public OpenAiService(ResponsesClient client)
    {
        _client = client;
    }

    /// <inheritdoc/>
    public async Task<string> GetResponseAsync(AiRequest request, CancellationToken ct = default)
    {
        AiResult result = await GetResultAsync(request, ct);
        return result.Text;
    }

    /// <inheritdoc/>
    public async Task<AiResult> GetResultAsync(AiRequest request, CancellationToken ct = default)
    {
        Validate(request);
        CreateResponseOptions options = ToOptions(request);

        var stopwatch = Stopwatch.StartNew();
        ResponseResult response = await _client.CreateResponseAsync(options, ct);
        stopwatch.Stop();

        if (response.Status == ResponseStatus.Incomplete)
            throw new InvalidOperationException(
                $"The response was incomplete: {response.IncompleteStatusDetails?.Reason}");

        var usage = new TokenUsage(
            InputTokens: response.Usage?.InputTokenCount ?? 0,
            OutputTokens: response.Usage?.OutputTokenCount ?? 0,
            ReasoningTokens: response.Usage?.OutputTokenDetails?.ReasoningTokenCount ?? 0,
            CachedInputTokens: response.Usage?.InputTokenDetails?.CachedTokenCount ?? 0);

        return new AiResult(response.GetOutputText(), response.Model ?? request.Model, usage, stopwatch.Elapsed);
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<string> StreamResponseAsync(AiRequest request, [EnumeratorCancellation] CancellationToken ct = default)
    {
        Validate(request);
        CreateResponseOptions options = ToOptions(request);

        await foreach (StreamingResponseUpdate update in _client.CreateResponseStreamingAsync(options, ct))
        {
            switch (update)
            {
                case StreamingResponseOutputTextDeltaUpdate delta:
                    yield return delta.Delta;
                    break;
                case StreamingResponseIncompleteUpdate incomplete:
                    throw new InvalidOperationException(
                        $"The response was incomplete: {incomplete.Response.IncompleteStatusDetails?.Reason}");
                case StreamingResponseFailedUpdate failed:
                    throw new InvalidOperationException($"The response failed: {failed.Response.Error?.Message}");
                case StreamingResponseErrorUpdate error:
                    throw new InvalidOperationException($"The stream failed: {error.Message}");
            }
        }
    }


    private static void Validate(AiRequest request)
    {
        var model = OpenAiModels.Find(request.Model)
            ?? throw new ArgumentException(
                $"Unknown OpenAI model '{request.Model}'. See OpenAiModels.All for supported models.");

        if (!model.AllowsSampling(request.ReasoningEffort) && (request.Temperature is not null || request.TopP is not null))
            throw new NotSupportedException(model.SupportsSamplingWithoutReasoning
                ? $"{model.Id} only supports Temperature or TopP when ReasoningEffort is None."
                : $"{model.Id} does not support Temperature or TopP.");

        if (request.Temperature > 2f)
            throw new ArgumentOutOfRangeException(nameof(request.Temperature), "OpenAI requires Temperature to be between 0 and 2.");

        if (!model.SupportsReasoning && request.ReasoningEffort is not null)
            throw new NotSupportedException($"{model.Id} is not a reasoning model and does not support ReasoningEffort.");
    }

    private static CreateResponseOptions ToOptions(AiRequest request)
    {
        var options = new CreateResponseOptions
        {
            Model = request.Model,
            Instructions = request.Instructions,
            Temperature = request.Temperature,
            TopP = request.TopP,
            MaxOutputTokenCount = request.MaxOutputTokens,
        };

        if (request.ReasoningEffort is { } effort)
        {
            options.ReasoningOptions = new ResponseReasoningOptions
            {
                ReasoningEffortLevel = effort switch
                {
                    ReasoningEffort.None => ResponseReasoningEffortLevel.None,
                    ReasoningEffort.Low => ResponseReasoningEffortLevel.Low,
                    ReasoningEffort.Medium => ResponseReasoningEffortLevel.Medium,
                    ReasoningEffort.High => ResponseReasoningEffortLevel.High,
                    _ => throw new ArgumentOutOfRangeException(nameof(request), $"Unknown reasoning effort '{effort}'."),
                }
            };
        }

        foreach (var msg in request.Messages)
        {
            options.InputItems.Add(msg.Role switch
            {
                ChatRole.Assistant => ResponseItem.CreateAssistantMessageItem(msg.Content),
                ChatRole.Developer => ResponseItem.CreateDeveloperMessageItem(msg.Content),
                _ => ResponseItem.CreateUserMessageItem(msg.Content),
            });
        }



        return options;
    }
}