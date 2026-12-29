namespace YouTubeStudyGuide.Models;

public sealed class CaptionSegment
{
    public TimeSpan Start { get; set; }

    public TimeSpan Duration { get; set; }

    public string Text { get; set; } = string.Empty; // The text of the caption segment. 

    public TimeSpan End => Start + Duration;

    public string Timestamp =>
        Start.ToString(@"hh\:mm\:ss");
}