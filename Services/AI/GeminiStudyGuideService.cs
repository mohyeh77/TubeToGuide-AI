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

        var chunks = TranscriptChunker.Split(
            transcript.CleanText,
            options.MaximumChunkCharacters
        );

        var notes = new List<string>();

        for (int i = 0; i < chunks.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(
                $"Gemini: Analyzing transcript {i + 1}/{chunks.Count}..."
            );

            var prompt = $"""
            Analyze this transcript section.

            Video title: {transcript.VideoTitle}

            Transcript section: {i + 1} of {chunks.Count}

            Preserve all important concepts, explanations,
            code examples, and timestamps.

            Produce detailed structured educational notes.

            Do not create a final study guide yet.

            TRANSCRIPT:

            {chunks[i]}
            """;

            var response = await GenerateContentAsync(
                prompt,
                options,
                cancellationToken
            );

            notes.Add(response);
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "Gemini: Synthesizing the complete study guide..."
        );

        var synthesisPrompt = $"""
        Create the final comprehensive study guide.

        VIDEO TITLE:
        {transcript.VideoTitle}

        ORIGINAL LANGUAGE:
        {transcript.LanguageName}

        TOTAL DURATION:
        {transcript.Duration}

        You previously received {chunks.Count} transcript sections.

        Below are the educational notes extracted from all sections.

        Your task is to synthesize them into ONE coherent,
        detailed, logically ordered study guide.

        Remove unnecessary repetition while preserving
        all important information.

        Include a complete table of contents, explanations,
        examples, analogies, code, Mermaid diagrams,
        knowledge checks, answers, and glossary.

        IMPORTANT:

        Preserve original timestamps.
        Never invent capture-frame timestamps.
        Add capture placeholders only when supported
        by the supplied timestamps.

        STUDY GUIDE NOTES:

        {string.Join("\n\n====================\n\n", notes)}
        """;

        var finalGuide = await GenerateContentAsync(
            synthesisPrompt,
            options,
            cancellationToken
        );

        progress?.Report(
            "Gemini: Study guide generated successfully."
        );

        return finalGuide;
    }

    private async Task<string> GenerateContentAsync(
        string prompt,
        AiRequestOptions options,
        CancellationToken cancellationToken)
    {
        var model = Uri.EscapeDataString(options.Model);

        var url =
            $"{ApiBaseUrl}{model}:generateContent"
            + $"?key={Uri.EscapeDataString(options.ApiKey)}";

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

                maxOutputTokens = options.MaximumOutputTokens,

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