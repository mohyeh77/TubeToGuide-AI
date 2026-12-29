using System.Net.Http;
using System.Text.Json;
using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed class GeminiModelCatalogService
{
    private readonly HttpClient _httpClient;

    public GeminiModelCatalogService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<IReadOnlyList<GeminiModelInfo>> GetModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("Gemini API key is required.");

        var models = new List<GeminiModelInfo>();
        string? pageToken = null;

        do
        {
            var url = "https://generativelanguage.googleapis.com/v1beta/models?pageSize=100";

            if (!string.IsNullOrWhiteSpace(pageToken))
            {
                url += $"&pageToken={Uri.EscapeDataString(pageToken)}";
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            // Do not put the API key in the URL.
            request.Headers.Add("x-goog-api-key", apiKey);

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            var json = await response.Content.ReadAsStringAsync(
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Gemini API returned {(int)response.StatusCode}: {json}");
            }

            using var document = JsonDocument.Parse(json);

            var root = document.RootElement;

            if (root.TryGetProperty("models", out var modelArray))
            {
                foreach (var item in modelArray.EnumerateArray())
                {
                    var methods = item.TryGetProperty(
                        "supportedGenerationMethods", out var methodsElement)
                        ? methodsElement.EnumerateArray()
                            .Select(x => x.GetString())
                            .ToList()
                        : new List<string?>();

                    if (!methods.Contains(
                            "generateContent",
                            StringComparer.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var fullName = item.TryGetProperty("name", out var name)
                        ? name.GetString() ?? string.Empty
                        : string.Empty;

                    var modelId = fullName.StartsWith(
                        "models/",
                        StringComparison.OrdinalIgnoreCase)
                        ? fullName["models/".Length..]
                        : fullName;

                    if (string.IsNullOrWhiteSpace(modelId))
                        continue;

                    var displayName = item.TryGetProperty(
                        "displayName", out var display)
                        ? display.GetString() ?? modelId
                        : modelId;

                    models.Add(new GeminiModelInfo
                    {
                        ModelId = modelId,
                        DisplayName = displayName,
                        InputTokenLimit = ReadInt(item, "inputTokenLimit"),
                        OutputTokenLimit = ReadInt(item, "outputTokenLimit")
                    });
                }
            }

            pageToken = root.TryGetProperty(
                "nextPageToken", out var nextPage)
                ? nextPage.GetString()
                : null;

        } while (!string.IsNullOrWhiteSpace(pageToken));

        return models
            .GroupBy(x => x.ModelId, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(x => x.DisplayName)
            .ToList();
    }

    private static int ReadInt(JsonElement element, string property)
    {
        return element.TryGetProperty(property, out var value)
            && value.TryGetInt32(out var result)
                ? result
                : 0;
    }
}