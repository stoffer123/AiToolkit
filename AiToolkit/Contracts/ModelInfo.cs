namespace AiToolkit.Contracts;

/// <summary>
/// Describes a model supported by an <see cref="IAiService"/> and which parameters it accepts.
/// </summary>
/// <param name="Id">The provider's model ID, as passed to <c>PromptBuilder</c>.</param>
/// <param name="SupportsSampling">Whether the model accepts Temperature and TopP.</param>
/// <param name="SupportsReasoning">Whether the model accepts ReasoningEffort.</param>
/// <param name="ShutdownDate">
/// The date the provider removes the model, or <see langword="null"/> if none is announced.
/// </param>
/// <param name="SupportsSamplingWithoutReasoning">
/// Whether a reasoning model accepts Temperature and TopP when ReasoningEffort is
/// <see cref="ReasoningEffort.None"/>. Ignored when <paramref name="SupportsSampling"/> is true.
/// </param>
public record ModelInfo(
    string Id,
    bool SupportsSampling,
    bool SupportsReasoning,
    DateOnly? ShutdownDate = null,
    bool SupportsSamplingWithoutReasoning = false)
{
    /// <summary>
    /// Whether the model accepts Temperature and TopP with the given reasoning effort.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> means no effort was set, so the provider uses the model's
    /// default effort. That default is not <see cref="ReasoningEffort.None"/>, so sampling
    /// is only allowed when <see cref="ReasoningEffort.None"/> is set explicitly.
    /// </remarks>
    /// <param name="effort">The reasoning effort of the request, or <see langword="null"/> if none is set.</param>
    public bool AllowsSampling(ReasoningEffort? effort) =>
        SupportsSampling || (SupportsSamplingWithoutReasoning && effort == ReasoningEffort.None);

    /// <summary>Whether the provider has announced a shutdown date for the model.</summary>
    public bool IsDeprecated => ShutdownDate is not null;
}