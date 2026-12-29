using System.Text;

namespace YouTubeStudyGuide.Services.AI;

public static class TranscriptChunker
{
    public static IReadOnlyList<string> Split(
        string transcript,
        int maximumCharacters = 18000)
    {
        if (string.IsNullOrWhiteSpace(transcript))
            throw new ArgumentException(
                "Transcript cannot be empty."
            );

        if (maximumCharacters < 1000)
            throw new ArgumentOutOfRangeException(
                nameof(maximumCharacters)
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

            if (text.Length > maximumCharacters)
            {
                Flush();

                for (int offset = 0;
                     offset < text.Length;
                     offset += maximumCharacters)
                {
                    chunks.Add(
                        text.Substring(
                            offset,
                            Math.Min(
                                maximumCharacters,
                                text.Length - offset
                            )
                        )
                    );
                }

                continue;
            }

            if (current.Length + text.Length + 2 >
                maximumCharacters)
            {
                Flush();
            }

            if (current.Length > 0)
                current.AppendLine();

            current.Append(text);
        }

        Flush();

        return chunks;

        void Flush()
        {
            if (current.Length == 0)
                return;

            chunks.Add(current.ToString());

            current.Clear();
        }
    }
}