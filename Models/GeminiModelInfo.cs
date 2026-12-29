namespace YouTubeStudyGuide.Models;

public sealed class GeminiModelInfo
{
    // Exact ID sent to the Gemini API.
    public string ModelId { get; init; } = string.Empty;

    // Friendly name displayed in the ComboBox.
    public string DisplayName { get; init; } = string.Empty;

    public int InputTokenLimit { get; init; }

    public int OutputTokenLimit { get; init; }

    public override string ToString() => DisplayName;
}