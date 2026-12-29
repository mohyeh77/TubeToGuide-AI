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

        var chunks = TranscriptChunker.Split(
            transcript.CleanText,
            options.MaximumChunkCharacters
        );

        var notes = new List<string>();

        for (int i = 0; i < chunks.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(
                $"OpenAI-compatible API: Analyzing section "
                + $"{i + 1}/{chunks.Count}..."
            );

            var prompt = $"""
            Analyze this section of a video transcript.

            Video: {transcript.VideoTitle}

            Section: {i + 1}/{chunks.Count}

            Create detailed educational notes.

            Preserve important technical concepts,
            examples, code, and original timestamps.

            Do not create the final guide yet.

            TRANSCRIPT:

            {chunks[i]}
            """;

            var result = await SendChatRequestAsync(
                baseUrl,
                prompt,
                options,
                cancellationToken
            );

            notes.Add(result);
        }

        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(
            "Synthesizing all transcript sections..."
        );

        var finalPrompt = $"""
        Produce one complete, comprehensive study guide
        based on all the following educational notes.

        VIDEO:
        {transcript.VideoTitle}

        LANGUAGE:
        {transcript.LanguageName}

        DURATION:
        {transcript.Duration}

        Integrate all sections into a logically organized
        educational document.

        Include:
        - Table of contents.
        - Learning objectives.
        - Detailed explanations.
        - Practical analogies.
        - Complete code examples where appropriate.
        - Mermaid diagrams.
        - Valid screenshot placeholders.
        - Common mistakes.
        - Knowledge-check questions and answers.
        - Glossary.

        Never invent timestamps or claim unverified code
        was executed.

        NOTES:

        {string.Join("\n\n----------------\n\n", notes)}
        """;

        var guide = await SendChatRequestAsync(
            baseUrl,
            finalPrompt,
            options,
            cancellationToken
        );

        progress?.Report(
            "OpenAI-compatible study guide completed."
        );

        return guide;
    }

    private async Task<string> SendChatRequestAsync(
        string baseUrl,
        string prompt,
        AiRequestOptions options,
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

            max_tokens = options.MaximumOutputTokens,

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

            try
            {
                using var response = await _httpClient.SendAsync(
                    request,
                    cancellationToken
                );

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

                if (!IsTransient(response.StatusCode) ||
                    attempt == 3)
                {
                    throw new HttpRequestException(
                        $"AI API error ({(int)response.StatusCode}): "
                        + ExtractError(json),
                        null,
                        response.StatusCode
                    );
                }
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
        catch
        {
            return json;
        }
    }
}