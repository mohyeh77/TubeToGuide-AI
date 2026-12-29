using System.Text;

namespace YouTubeStudyGuide.Services.AI;

public static class TranscriptChunker
{
    public static IReadOnlyList<string> Split(
        string transcript,
        int maximumCharacters = 18000,
        int maximumTokens = 0)
    {
        if (string.IsNullOrWhiteSpace(transcript))
            throw new ArgumentException(
                "Transcript cannot be empty."
            );

        if (maximumCharacters < 1000)
            throw new ArgumentOutOfRangeException(
                nameof(maximumCharacters)
            );

        if (maximumTokens < 0)
            throw new ArgumentOutOfRangeException(
                nameof(maximumTokens)
            );

        var paragraphs = transcript
            .Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries
            );

        var chunks = new List<string>();

        var current = new StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            var text = paragraph.Trim();

            if (text.Length == 0)
                continue;

            if (ExceedsLimit(text))
            {
                Flush();

                AddOversizedText(text);

                continue;
            }

            if (current.Length > 0 &&
                ExceedsLimit(current + "\n" + text))
            {
                Flush();
            }

            if (current.Length > 0)
                current.AppendLine();

            current.Append(text);
        }

        Flush();

        return chunks;

        bool ExceedsLimit(string text)
        {
            return text.Length > maximumCharacters ||
                   (maximumTokens > 0 &&
                    AiTokenBudget.EstimateTokens(text) > maximumTokens);
        }

        void AddOversizedText(string text)
        {
            var offset = 0;

            while (offset < text.Length)
            {
                var remaining = text.Length - offset;
                var length = Math.Min(maximumCharacters, remaining);

                if (maximumTokens > 0)
                {
                    var tokenLength = FindTokenBoundedLength(
                        text.AsSpan(offset, remaining),
                        maximumTokens
                    );

                    length = Math.Min(length, tokenLength);
                }

                length = Math.Max(1, length);

                chunks.Add(text.Substring(offset, length));
                offset += length;
            }
        }

        void Flush()
        {
            if (current.Length == 0)
                return;

            chunks.Add(current.ToString());

            current.Clear();
        }
    }

    private static int FindTokenBoundedLength(
        ReadOnlySpan<char> text,
        int maximumTokens)
    {
        var low = 1;
        var high = text.Length;
        var best = 1;

        while (low <= high)
        {
            var middle = low + ((high - low) / 2);

            if (AiTokenBudget.EstimateTokens(text[..middle]) <= maximumTokens)
            {
                best = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return best;
    }
}