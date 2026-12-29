namespace YouTubeStudyGuide.Models;

public sealed class WorkflowOptions
{
    public bool ExportCleanedTranscript { get; set; } = true;

    public bool GenerateStudyGuide { get; set; } = true;

    public bool CaptureScreenshots { get; set; } = true;
    
    public bool KeepDownloadedVideo { get; set; } = false;

    public string OutputDirectory { get; set; } =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            ),
            "YouTubeStudyGuides"
        );

    public int TimestampIntervalSeconds { get; set; } = 75;

    public int MaximumFrames { get; set; } = 30;

    public string PreferredLanguage { get; set; } = "en";
}