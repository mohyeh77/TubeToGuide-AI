namespace YouTubeStudyGuide.SmartTranscript;

public sealed class SmartTranscriptOptions
{
    public int TimestampIntervalSeconds { get; init; } = 75;

    public int ParagraphSentenceLimit { get; init; } = 4;

    public int ParagraphCharacterLimit { get; init; } = 550;

    public int MinimumSentencesForTopicShift { get; init; } = 2;

    public double NearDuplicateSimilarityThreshold { get; init; } = 0.90;

    public void Validate()
    {
        if (TimestampIntervalSeconds < 15)
            throw new ArgumentOutOfRangeException(
                nameof(TimestampIntervalSeconds),
                "Timestamp interval must be at least 15 seconds.");

        if (ParagraphSentenceLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(ParagraphSentenceLimit));

        if (ParagraphCharacterLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(ParagraphCharacterLimit));

        if (MinimumSentencesForTopicShift < 1)
            throw new ArgumentOutOfRangeException(nameof(MinimumSentencesForTopicShift));

        if (NearDuplicateSimilarityThreshold is < 0.80 or > 1.0)
            throw new ArgumentOutOfRangeException(
                nameof(NearDuplicateSimilarityThreshold),
                "Near-duplicate similarity must be between 0.80 and 1.0.");
    }
}
