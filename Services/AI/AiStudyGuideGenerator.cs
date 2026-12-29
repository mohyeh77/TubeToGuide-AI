using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public interface IAiStudyGuideGenerator
{
    Task<string> GenerateStudyGuideAsync(
        TranscriptResult transcript,
        AiRequestOptions options,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}