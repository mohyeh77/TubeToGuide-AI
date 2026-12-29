namespace YouTubeStudyGuide.Models;

public sealed class AiRequestOptions
{
    public AiProvider Provider { get; set; }

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public int MaximumChunkCharacters { get; set; } = 18000;

    public int MaximumOutputTokens { get; set; } = 12000;

    public int InputTokenLimit { get; set; }

    public int OutputTokenLimit { get; set; }

    public int TokenSafetyMargin { get; set; } = 512;

    public double Temperature { get; set; } = 0.3;
}