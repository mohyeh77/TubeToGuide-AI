using System.Text;
using System.Text.RegularExpressions;

namespace YouTubeStudyGuide.Models;

public static class FileNameHelper
{
    private static readonly char[] InvalidCharacters =
        Path.GetInvalidFileNameChars()
            .Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' })
            .Distinct()
            .ToArray();

    public static string Sanitize(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "Untitled";

        var builder = new StringBuilder(fileName.Length);

        foreach (char character in fileName)
        {
            builder.Append(
                InvalidCharacters.Contains(character)
                    ? '_'
                    : character
            );
        }

        var result = Regex.Replace(
            builder.ToString(),
            @"\s+",
            " "
        ).Trim().TrimEnd('.');

        if (string.IsNullOrWhiteSpace(result))
            result = "Untitled";

        const int maximumLength = 120;

        if (result.Length > maximumLength)
            result = result[..maximumLength].TrimEnd();

        return result;
    }
}