using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed record AiRequestBudget(
    int EstimatedInputTokens,
    int MaximumOutputTokens,
    int InputTokenLimit,
    int OutputTokenLimit,
    int SafetyMarginTokens)
{
    public bool HasKnownInputLimit => InputTokenLimit > 0;

    public bool Fits =>
        MaximumOutputTokens > 0 &&
        (!HasKnownInputLimit ||
         EstimatedInputTokens + MaximumOutputTokens <= InputTokenLimit);
}

public sealed record AiChunkPlan(
    int MaximumOutputTokens,
    int MaximumChunkTokens,
    int MaximumChunkCharacters);

public static class AiTokenBudget
{
    // Conservative estimate: English is usually closer to 4 chars/token,
    // while Arabic and code can be closer to 2-3 chars/token.
    private const double CharactersPerToken = 3.0;

    private const int PromptOverheadTokens = 32;

    private const int MinimumOutputTokens = 512;

    public static int EstimateTokens(string? text)
    {
        return string.IsNullOrEmpty(text)
            ? 0
            : EstimateTokens(text.AsSpan());
    }

    public static int EstimateTokens(ReadOnlySpan<char> text)
    {
        return text.IsEmpty
            ? 0
            : (int)Math.Ceiling(text.Length / CharactersPerToken);
    }

    public static AiRequestBudget Create(
        AiRequestOptions options,
        string systemPrompt,
        string userPrompt)
    {
        ArgumentNullException.ThrowIfNull(options);

        var estimatedInput =
            EstimateTokens(systemPrompt) +
            EstimateTokens(userPrompt) +
            PromptOverheadTokens;

        var maximumOutputTokens = CalculateMaximumOutputTokens(
            options,
            estimatedInput
        );

        return new AiRequestBudget(
            estimatedInput,
            maximumOutputTokens,
            options.InputTokenLimit,
            options.OutputTokenLimit,
            GetSafetyMargin(options)
        );
    }

    public static AiChunkPlan CreateChunkPlan(
        AiRequestOptions options,
        string systemPrompt,
        string promptWithoutChunk)
    {
        ArgumentNullException.ThrowIfNull(options);

        var requestedOutput = options.MaximumOutputTokens > 0
            ? options.MaximumOutputTokens
            : 12000;

        var outputLimit = options.OutputTokenLimit > 0
            ? options.OutputTokenLimit
            : int.MaxValue;

        var maximumOutputTokens = Math.Min(
            requestedOutput,
            outputLimit
        );

        if (options.InputTokenLimit <= 0)
        {
            return new AiChunkPlan(
                maximumOutputTokens,
                0,
                options.MaximumChunkCharacters
            );
        }

        var fixedInputTokens =
            EstimateTokens(systemPrompt) +
            EstimateTokens(promptWithoutChunk) +
            PromptOverheadTokens;

        var availableChunkTokens =
            options.InputTokenLimit -
            fixedInputTokens -
            maximumOutputTokens -
            GetSafetyMargin(options);

        if (availableChunkTokens < 1)
        {
            var minimumOutputTokens = Math.Min(
                maximumOutputTokens,
                MinimumOutputTokens
            );

            availableChunkTokens =
                options.InputTokenLimit -
                fixedInputTokens -
                minimumOutputTokens -
                GetSafetyMargin(options);

            if (availableChunkTokens < 1)
            {
                throw new InvalidOperationException(
                    $"The selected model's context window "
                    + $"({options.InputTokenLimit:N0} tokens) is too small "
                    + "for the study-guide prompt and a useful response. "
                    + "Choose a model with a larger context window."
                );
            }

            maximumOutputTokens = minimumOutputTokens;
        }

        return new AiChunkPlan(
            maximumOutputTokens,
            availableChunkTokens,
            options.MaximumChunkCharacters
        );
    }

    private static int CalculateMaximumOutputTokens(
        AiRequestOptions options,
        int estimatedInputTokens)
    {
        var requestedOutput = options.MaximumOutputTokens > 0
            ? options.MaximumOutputTokens
            : 12000;

        var outputLimit = options.OutputTokenLimit > 0
            ? options.OutputTokenLimit
            : int.MaxValue;

        var maximumOutputTokens = Math.Min(
            requestedOutput,
            outputLimit
        );

        if (options.InputTokenLimit > 0)
        {
            var availableOutputTokens =
                options.InputTokenLimit -
                estimatedInputTokens -
                GetSafetyMargin(options);

            maximumOutputTokens = Math.Min(
                maximumOutputTokens,
                Math.Max(0, availableOutputTokens)
            );
        }

        return maximumOutputTokens;
    }

    private static int GetSafetyMargin(AiRequestOptions options)
    {
        return Math.Max(0, options.TokenSafetyMargin);
    }
}
