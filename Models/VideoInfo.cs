namespace YouTubeStudyGuide.Models;

public sealed class VideoInfo
{
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string ThumbnailUrl { get; set; } = string.Empty;

    public TimeSpan Duration { get; set; }

    public string Url { get; set; } = string.Empty;

    public IReadOnlyList<CaptionLanguage> AvailableLanguages
    {
        get;
        set;
    } = Array.Empty<CaptionLanguage>();

    public string FormattedDuration =>
        Duration.ToString(@"hh\:mm\:ss");

    public string SafeFileName =>
        FileNameHelper.Sanitize(Title);
}