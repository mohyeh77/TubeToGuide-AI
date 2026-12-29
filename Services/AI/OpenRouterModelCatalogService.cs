using System.Text.Json;
using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed class OpenRouterModelCatalogService
{
    private static readonly Uri ModelsUri =
        new("https://openrouter.ai/api/v1/models");

    private readonly HttpClient _httpClient;

    public OpenRouterModelCatalogService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<AiModelInfo>> GetModelsAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ModelsUri);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"OpenRouter API returned {(int)response.StatusCode}: {ReadError(json)}",
                null,
                response.StatusCode);
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        if (!root.TryGetProperty("data", out var modelArray) ||
            modelArray.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "OpenRouter returned a model catalog with an unexpected format.");
        }

        return modelArray
            .EnumerateArray()
            .Where(SupportsTextOutput)
            .Select(ReadModel)
            .Where(model => !string.IsNullOrWhiteSpace(model.ModelId))
            .GroupBy(model => model.ModelId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(model => model.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool SupportsTextOutput(JsonElement model)
    {
        if (model.ValueKind != JsonValueKind.Object)
            return false;

        if (!model.TryGetProperty("architecture", out var architecture) ||
            architecture.ValueKind != JsonValueKind.Object ||
            !architecture.TryGetProperty("output_modalities", out var modalities) ||
            modalities.ValueKind != JsonValueKind.Array)
        {
            return true;
        }

        return modalities.EnumerateArray().Any(modality =>
            modality.ValueKind == JsonValueKind.String &&
            string.Equals(
                modality.GetString(),
                "text",
                StringComparison.OrdinalIgnoreCase));
    }

    private static AiModelInfo ReadModel(JsonElement model)
    {
        var modelId = ReadString(model, "id");
        var displayName = ReadString(model, "name");

        var inputLimit = ReadInt(model, "context_length");
        var outputLimit = model.TryGetProperty("top_provider", out var provider) &&
                          provider.ValueKind == JsonValueKind.Object
            ? ReadInt(provider, "max_completion_tokens")
            : 0;

        return new AiModelInfo
        {
            ModelId = modelId,
            DisplayName = string.IsNullOrWhiteSpace(displayName)
                ? modelId
                : displayName,
            InputTokenLimit = inputLimit,
            OutputTokenLimit = outputLimit
        };
    }

    private static string ReadString(JsonElement element, string property)
    {
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(property, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
    }

    private static int ReadInt(JsonElement element, string property)
    {
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(property, out var value) &&
               value.ValueKind == JsonValueKind.Number &&
               value.TryGetInt32(out var result)
            ? result
            : 0;
    }

    private static string ReadError(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("error", out var error))
            {
                if (error.ValueKind == JsonValueKind.Object &&
                    error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? json;
                }

                return error.ToString();
            }
        }
        catch (JsonException)
        {
        }

        return json;
    }
}
