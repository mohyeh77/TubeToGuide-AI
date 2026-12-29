namespace YouTubeStudyGuide.Models;

public sealed class AiModelInfo
{
    public string ModelId { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public int InputTokenLimit { get; init; }

    public int OutputTokenLimit { get; init; }

    public override string ToString() => DisplayName;
}
