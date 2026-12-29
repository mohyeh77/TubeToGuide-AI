using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed class OpenAiStudyGuideService : IAiStudyGuideGenerator
{
    private readonly HttpClient _httpClient;

    public OpenAiStudyGuideService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateStudyGuideAsync(
        TranscriptResult transcript,
        AiRequestOptions options,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transcript);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("API key is required.");

        if (string.IsNullOrWhiteSpace(options.Model))
            throw new ArgumentException("Model name is required.");

        var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
            ? "https://api.openai.com/v1"
            : options.BaseUrl.TrimEnd('/');

        if (!Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttps
                && baseUri.Host != "localhost"
                && baseUri.Host != "127.0.0.1"))
        {
            throw new ArgumentException(
                "The API endpoint must use HTTPS, except for local endpoints."
            );
        }

        var singlePassPrompt =
            StudyGuidePrompts.CreateSinglePassPrompt(transcript);

        var singlePassBudget = AiTokenBudget.Create(
            options,
            StudyGuidePrompts.SystemPrompt,
            singlePassPrompt
        );

        if (singlePassBudget.Fits)
        {
            progress?.Report(
                "AI provider: Generating the guide directly from the transcript..."
            );

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var singlePassGuide = await SendChatRequestAsync(
                baseUrl,
                singlePassPrompt,
                options,
                singlePassBudget.MaximumOutputTokens,
                cancellationToken
            );

            progress?.Report(
                $"AI provider: Single-pass generation completed in "
                + $"{stopwatch.Elapsed.TotalSeconds:F0} seconds."
            );

            return singlePassGuide;
        }

        var sectionPromptTemplate = StudyGuidePrompts.CreateSectionPrompt(
            transcript,
            string.Empty,
            1,
            1
        );

        var chunkPlan = AiTokenBudget.CreateChunkPlan(
            options,
            StudyGuidePrompts.SystemPrompt,
            sectionPromptTemplate
        );

        var chunks = TranscriptChunker.Split(
            transcript.CleanText,
            chunkPlan.MaximumChunkCharacters,
            chunkPlan.MaximumChunkTokens
        );

        var notes = new List<string>();

        for (int i = 0; i < chunks.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(
                $"OpenAI-compatible API: Analyzing section "
                + $"{i + 1}/{chunks.Count}..."
            );

            var prompt = StudyGuidePrompts.CreateSectionPrompt(
                transcript,
                chunks[i],
                i + 1,
                chunks.Count
            );

            var budget = AiTokenBudget.Create(
                options,
                StudyGuidePrompts.SystemPrompt,
                prompt
            );

            if (!budget.Fits)
            {
                throw new InvalidOperationException(
                    $"The selected model cannot fit transcript section "
                    + $"{i + 1} within its context window."
                );
            }

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await SendChatRequestAsync(
                baseUrl,
                prompt,
                options,
                budget.MaximumOutputTokens,
                cancellationToken
            );

            notes.Add(result);
            progress?.Report(
                $"AI provider: Section {i + 1}/{chunks.Count} completed in "
                + $"{stopwatch.Elapsed.TotalSeconds:F0} seconds."
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "Synthesizing all transcript sections..."
        );

        var finalPrompt = StudyGuidePrompts.CreateSynthesisPrompt(
            transcript,
            notes
        );

        var synthesisBudget = AiTokenBudget.Create(
            options,
            StudyGuidePrompts.SystemPrompt,
            finalPrompt
        );

        if (!synthesisBudget.Fits)
        {
            throw new InvalidOperationException(
                "The selected model cannot fit the combined section notes "
                + "within its context window. Choose a model with a larger "
                + "context window."
            );
        }

        var synthesisStopwatch = System.Diagnostics.Stopwatch.StartNew();
        var guide = await SendChatRequestAsync(
            baseUrl,
            finalPrompt,
            options,
            synthesisBudget.MaximumOutputTokens,
            cancellationToken
        );

        progress?.Report(
            $"AI provider: Synthesis completed in "
            + $"{synthesisStopwatch.Elapsed.TotalSeconds:F0} seconds."
        );

        return guide;
    }

    private async Task<string> SendChatRequestAsync(
        string baseUrl,
        string prompt,
        AiRequestOptions options,
        int maximumOutputTokens,
        CancellationToken cancellationToken)
    {
        var endpoint = $"{baseUrl}/chat/completions";

        var payload = new
        {
            model = options.Model,

            messages = new[]
            {
                new
                {
                    role = "system",
                    content = StudyGuidePrompts.SystemPrompt
                },

                new
                {
                    role = "user",
                    content = prompt
                }
            },

            temperature = options.Temperature,

            max_tokens = maximumOutputTokens,

            stream = false
        };

        for (int attempt = 0; attempt < 4; attempt++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                endpoint
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    options.ApiKey
                );

            request.Content = JsonContent.Create(payload);

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(
                    request,
                    cancellationToken
                );
            }
            catch (HttpRequestException) when (attempt < 3)
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(
                        Math.Pow(2, attempt + 1)
                    ),
                    cancellationToken
                );
                continue;
            }

            using (response)
            {
                var json = await response.Content.ReadAsStringAsync(
                    cancellationToken
                );

                if (response.IsSuccessStatusCode)
                {
                    var root = JsonNode.Parse(json);

                    var content = root?["choices"]?
                        [0]?["message"]?["content"]
                        ?.GetValue<string>();

                    if (string.IsNullOrWhiteSpace(content))
                    {
                        throw new InvalidOperationException(
                            "AI provider returned an empty response."
                        );
                    }

                    return content;
                }

                if (!IsTransient(response.StatusCode) || attempt == 3)
                {
                    throw new HttpRequestException(
                        $"AI API error ({(int)response.StatusCode}): "
                        + ExtractError(json),
                        null,
                        response.StatusCode
                    );
                }
            }

            await Task.Delay(
                TimeSpan.FromSeconds(
                    Math.Pow(2, attempt + 1)
                ),
                cancellationToken
            );
        }

        throw new HttpRequestException(
            "AI request failed after multiple attempts."
        );
    }

    private static bool IsTransient(HttpStatusCode status)
    {
        return status == HttpStatusCode.TooManyRequests
            || status == HttpStatusCode.RequestTimeout
            || (int)status >= 500;
    }

    private static string ExtractError(string json)
    {
        try
        {
            return JsonNode.Parse(json)?["error"]?["message"]
                ?.GetValue<string>()
                ?? json;
        }
        catch (System.Text.Json.JsonException)
        {
            return json;
        }
    }
}