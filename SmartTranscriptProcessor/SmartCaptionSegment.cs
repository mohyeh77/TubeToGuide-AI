namespace YouTubeStudyGuide.SmartTranscript;

public sealed class SmartCaptionSegment
{
    public TimeSpan Start { get; init; }

    public TimeSpan Duration { get; init; }

    public string Text { get; init; } = string.Empty;
}
