namespace YouTubeStudyGuide.Models;

public sealed class FrameCapture
{
    public TimeSpan Timestamp { get; set; }

    public string Description { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string RelativePath { get; set; } = string.Empty;

    public bool IsCaptured { get; set; }
}