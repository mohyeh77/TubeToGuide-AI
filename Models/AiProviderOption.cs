namespace YouTubeStudyGuide.Models;

public sealed class AiProviderOption
{
    public AiProvider Value { get; init; }

    public string Name { get; init; } = string.Empty;

    public override string ToString() => Name;
}