namespace YouTubeStudyGuide.SmartTranscript;

public sealed class SmartTranscriptOutput
{
    public string Text { get; init; } = string.Empty;

    public int OriginalWordCount { get; init; }

    public int ProcessedWordCount { get; init; }

    public int RemovedSegmentCount { get; init; }

    public int TimestampCount { get; init; }
}
