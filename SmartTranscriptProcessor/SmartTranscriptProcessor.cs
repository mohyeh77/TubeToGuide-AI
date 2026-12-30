using System.Text;
using System.Text.RegularExpressions;

namespace YouTubeStudyGuide.SmartTranscript;

public sealed class SmartTranscriptProcessor
{
    private static readonly Regex WhitespaceRegex = new(
        @"\s+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex WordRegex = new(
        @"[\p{L}\p{N}]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SentenceEndingRegex = new(
        @"[.!?؟。！？]\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TransitionRegex = new(
        @"^(Now,?\s+)?(let's|let us|we'll|we will) "
        + @"(start|look|take a look|talk|dive|jump|move|focus|examine|explore|see)\b"
        + @"|^(Next|Secondly|Thirdly|Finally|Lastly),?\s+(we|let's|you|I)\b"
        + @"|^(In summary|To summarize|To wrap up|In conclusion|Overall|Ultimately),?\b"
        + @"|^(However|On the other hand|In contrast|Conversely),?\b"
        + @"|^(For example|For instance|As an example),?\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public SmartTranscriptOutput Process(
        IReadOnlyList<SmartCaptionSegment> segments,
        SmartTranscriptOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(segments);
        options ??= new SmartTranscriptOptions();
        options.Validate();

        var cleaned = new List<SmartCaptionSegment>(segments.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var previousText = string.Empty;
        var removedCount = 0;

        foreach (var segment in segments)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = CleanText(segment.Text);
            if (text.Length == 0)
                continue;

            var normalized = Normalize(text);
            if (normalized.Length == 0)
                continue;

            if (normalized == previousText ||
                !seen.Add(normalized))
            {
                removedCount++;
                continue;
            }

            if (cleaned.Count > 0 &&
                IsNearDuplicate(cleaned[^1].Text, text,
                    options.NearDuplicateSimilarityThreshold))
            {
                removedCount++;
                continue;
            }

            cleaned.Add(new SmartCaptionSegment
            {
                Start = segment.Start,
                Duration = segment.Duration,
                Text = text
            });

            previousText = normalized;
        }

        var output = new StringBuilder();
        var paragraph = new StringBuilder();
        var nextTimestamp = TimeSpan.Zero;
        var timestampCount = 0;
        var sentenceCount = 0;
        TimeSpan? previousEnd = null;

        foreach (var segment in cleaned)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (segment.Start >= nextTimestamp)
            {
                FlushParagraph();
                AppendTimestamp(segment.Start);
                timestampCount++;
                nextTimestamp = segment.Start +
                    TimeSpan.FromSeconds(options.TimestampIntervalSeconds);
            }

            if (previousEnd.HasValue &&
                segment.Start - previousEnd.Value > TimeSpan.FromSeconds(2.5))
            {
                FlushParagraph();
            }

            if (paragraph.Length > 0)
                paragraph.Append(' ');

            paragraph.Append(segment.Text);
            sentenceCount += SentenceEndingRegex.IsMatch(segment.Text) ? 1 : 0;

            var topicShift = TransitionRegex.IsMatch(segment.Text) &&
                sentenceCount >= options.MinimumSentencesForTopicShift;

            if (paragraph.Length > options.ParagraphCharacterLimit ||
                sentenceCount >= options.ParagraphSentenceLimit ||
                topicShift)
            {
                FlushParagraph();
            }

            previousEnd = segment.Start + segment.Duration;
        }

        FlushParagraph();

        var textOutput = output.ToString().Trim();
        return new SmartTranscriptOutput
        {
            Text = textOutput,
            OriginalWordCount = CountWords(segments),
            ProcessedWordCount = CountWords(textOutput),
            RemovedSegmentCount = removedCount,
            TimestampCount = timestampCount
        };

        void AppendTimestamp(TimeSpan timestamp)
        {
            if (output.Length > 0)
                output.AppendLine();

            output.AppendLine(
                $"[TIMESTAMP: {timestamp:hh\\:mm\\:ss}]");
            output.AppendLine();
        }

        void FlushParagraph()
        {
            if (paragraph.Length == 0)
                return;

            output.AppendLine(paragraph.ToString().Trim());
            output.AppendLine();
            paragraph.Clear();
            sentenceCount = 0;
        }
    }

    private static string CleanText(string text)
    {
        return WhitespaceRegex.Replace(text ?? string.Empty, " ").Trim();
    }

    private static string Normalize(string text)
    {
        return string.Concat(
            WordRegex.Matches(text.ToLowerInvariant())
                .Select(match => match.Value));
    }

    private static bool IsNearDuplicate(
        string first,
        string second,
        double threshold)
    {
        var firstWords = WordRegex.Matches(first.ToLowerInvariant())
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);
        var secondWords = WordRegex.Matches(second.ToLowerInvariant())
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);

        if (firstWords.Count < 3 || secondWords.Count < 3)
            return false;

        var intersection = firstWords.Intersect(secondWords).Count();
        var union = firstWords.Union(secondWords).Count();
        return union > 0 && (double)intersection / union >= threshold;
    }

    private static int CountWords(IEnumerable<SmartCaptionSegment> segments)
    {
        return segments.Sum(segment =>
            WordRegex.Matches(segment.Text).Count);
    }

    private static int CountWords(string text)
    {
        return WordRegex.Matches(text).Count;
    }
}
