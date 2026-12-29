using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed class GeminiStudyGuideService : IAiStudyGuideGenerator
{
    private readonly HttpClient _httpClient;

    private const string ApiBaseUrl =
        "https://generativelanguage.googleapis.com/v1beta/models/";

    public GeminiStudyGuideService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateStudyGuideAsync(
        TranscriptResult transcript,
        AiRequestOptions options,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Validate(transcript, options);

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
                "Gemini: Generating the guide directly from the transcript..."
            );

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var guide = await GenerateContentAsync(
                singlePassPrompt,
                options,
                singlePassBudget.MaximumOutputTokens,
                cancellationToken
            );

            progress?.Report(
                $"Gemini: Single-pass generation completed in "
                + $"{stopwatch.Elapsed.TotalSeconds:F0} seconds."
            );

            return guide;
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
                $"Gemini: Analyzing transcript {i + 1}/{chunks.Count}..."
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
                    $"The selected Gemini model cannot fit transcript section "
                    + $"{i + 1} within its context window."
                );
            }

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var response = await GenerateContentAsync(
                prompt,
                options,
                budget.MaximumOutputTokens,
                cancellationToken
            );

            notes.Add(response);
            progress?.Report(
                $"Gemini: Section {i + 1}/{chunks.Count} completed in "
                + $"{stopwatch.Elapsed.TotalSeconds:F0} seconds."
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "Gemini: Synthesizing the complete study guide..."
        );

        var synthesisPrompt = StudyGuidePrompts.CreateSynthesisPrompt(
            transcript,
            notes
        );

        var synthesisBudget = AiTokenBudget.Create(
            options,
            StudyGuidePrompts.SystemPrompt,
            synthesisPrompt
        );

        if (!synthesisBudget.Fits)
        {
            throw new InvalidOperationException(
                "The selected Gemini model cannot fit the combined section "
                + "notes within its context window. Choose a model with a "
                + "larger context window."
            );
        }

        var synthesisStopwatch = System.Diagnostics.Stopwatch.StartNew();
        var finalGuide = await GenerateContentAsync(
            synthesisPrompt,
            options,
            synthesisBudget.MaximumOutputTokens,
            cancellationToken
        );

        progress?.Report(
            $"Gemini: Synthesis completed in "
            + $"{synthesisStopwatch.Elapsed.TotalSeconds:F0} seconds."
        );

        return finalGuide;
    }

    private async Task<string> GenerateContentAsync(
        string prompt,
        AiRequestOptions options,
        int maximumOutputTokens,
        CancellationToken cancellationToken)
    {
        var model = Uri.EscapeDataString(options.Model);

        var url =
            $"{ApiBaseUrl}{model}:generateContent";

        var payload = new
        {
            systemInstruction = new
            {
                parts = new[]
                {
                    new
                    {
                        text = StudyGuidePrompts.SystemPrompt
                    }
                }
            },

            contents = new[]
            {
                new
                {
                    role = "user",

                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },

            generationConfig = new
            {
                temperature = options.Temperature,

                maxOutputTokens = maximumOutputTokens,

                responseMimeType = "text/plain"
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            url
        )
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("x-goog-api-key", options.ApiKey);

        using var response = await SendWithRetryAsync(
            request,
            cancellationToken
        );

        var json = await response.Content.ReadAsStringAsync(
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Gemini API error ({(int)response.StatusCode}): "
                + ExtractError(json),
                null,
                response.StatusCode
            );
        }

        var root = JsonNode.Parse(json);

        var text = root?["candidates"]?
            [0]?["content"]?["parts"]?
            .AsArray()
            .Select(part => part?["text"]?.GetValue<string>())
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                "Gemini returned an empty response. "
                + "The response may have been blocked or truncated."
            );
        }

        return text;
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        HttpRequestMessage originalRequest,
        CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            using var request = new HttpRequestMessage(
                originalRequest.Method,
                originalRequest.RequestUri
            )
            {
                Content = originalRequest.Content is null
                    ? null
                    : new StringContent(
                        await originalRequest.Content.ReadAsStringAsync(
                            cancellationToken
                        ),
                        Encoding.UTF8,
                        "application/json"
                    )
            };

            foreach (var header in originalRequest.Headers)
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);

            try
            {
                var response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken
                );

                if (!IsTransient(response.StatusCode) ||
                    attempt == 3)
                {
                    return response;
                }

                var delay = TimeSpan.FromSeconds(
                    Math.Pow(2, attempt + 1)
                );

                response.Dispose();

                await Task.Delay(
                    delay,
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
            }
        }

        throw new HttpRequestException(
            "Gemini request failed after multiple attempts."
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
        catch (JsonException)
        {
            return json;
        }
    }

    private static void Validate(
        TranscriptResult transcript,
        AiRequestOptions options)
    {
        ArgumentNullException.ThrowIfNull(transcript);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(transcript.CleanText))
            throw new ArgumentException("Transcript is empty.");

        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("Gemini API key is required.");

        if (string.IsNullOrWhiteSpace(options.Model))
            throw new ArgumentException("Gemini model is required.");
    }
}