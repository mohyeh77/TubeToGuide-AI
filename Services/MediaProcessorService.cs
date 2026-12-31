// احتمال يكون طريقة افضل من كدهـ 
// مطلوب التعمق في مكتبة FFMpegCore علشان نقدر نعمل استخراج للفريمات من الفيديوهات

using System.Globalization;
using System.Text.RegularExpressions;
using YoutubeExplode.Videos.Streams;
using FFMpegCore;
using YoutubeExplode;
using YouTubeStudyGuide.Models;
using YoutubeExplode.Converter;

namespace YouTubeStudyGuide.Services;

public sealed class MediaProcessorService
{
    private readonly YoutubeClient _youtube;

    private static readonly Regex FramePlaceholderRegex = new(
        @"\[CAPTURE_FRAME:\s*"
        + @"(?<timestamp>\d{2}:\d{2}:\d{2})"
        + @"\s*\|\s*"
        + @"(?<description>[^\]]+)\]",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase
    );

    private readonly string _temporaryRoot;

    public MediaProcessorService()
    {
        _youtube = new YoutubeClient();

        _temporaryRoot = Path.Combine(
            Path.GetTempPath(),
            "YouTubeStudyGuide"
        );

        Directory.CreateDirectory(_temporaryRoot);
    }

    // ---------------------------------------------------------
    // MAIN PROCESSING METHOD
    // ---------------------------------------------------------

    public async Task<string> ProcessFramesAsync(
        string markdown,
        string videoId,
        string outputDirectory,
        int maximumFrames = 300000,
        IProgress<string>? progress = null,
        bool keepDownloadedVideo = false,
        CancellationToken cancellationToken = default,
        bool captureFrames = true,
        IProgress<double>? downloadProgress = null)
    {
        if (string.IsNullOrWhiteSpace(markdown) && !keepDownloadedVideo)
            throw new ArgumentException(
                "Markdown content cannot be empty.",
                nameof(markdown)
            );

        if (maximumFrames < 1)
            throw new ArgumentOutOfRangeException(
                nameof(maximumFrames)
            );

        var matches = captureFrames
            ? FramePlaceholderRegex.Matches(markdown)
            .Cast<Match>()
            .ToList()
            : [];

        if (matches.Count == 0 && !keepDownloadedVideo)
            return markdown;

        var captures = new List<FrameCapture>();
        var capturesByPlaceholder = new Dictionary<int, FrameCapture>();

        foreach (var match in matches)
        {
            if (captures.Count >= maximumFrames)
                break;

            cancellationToken.ThrowIfCancellationRequested();

            var timestampText = match.Groups["timestamp"].Value;

            var description = match.Groups["description"]
                .Value
                .Trim();

            if (!TimeSpan.TryParseExact(
                    timestampText,
                    @"hh\:mm\:ss",
                    CultureInfo.InvariantCulture,
                    out var timestamp))
            {
                continue;
            }

            var capture = new FrameCapture
            {
                Timestamp = timestamp,
                Description = description
            };

            captures.Add(capture);
            capturesByPlaceholder.Add(match.Index, capture);
        }

        if (captures.Count == 0 && !keepDownloadedVideo)
            return markdown;

        var workDirectory = Path.Combine(
            _temporaryRoot,
            Guid.NewGuid().ToString("N")
        );

        Directory.CreateDirectory(workDirectory);

        if (captures.Count > 0)
        {
            var assetsDirectory = Path.Combine(
                outputDirectory,
                "assets"
            );

            Directory.CreateDirectory(assetsDirectory);
        }

        try
        {
            progress?.Report(
                "Retrieving YouTube video stream..."
            );

            cancellationToken.ThrowIfCancellationRequested();

            var streamManifest = await _youtube.Videos
                .Streams
                .GetManifestAsync(
                    videoId,
                    cancellationToken
                );

            var audioStreams = streamManifest.GetAudioStreams();
            var audioStream = audioStreams
                .Where(audio =>
                    audio.AudioLanguage is null ||
                    audio.AudioLanguage.Value.Code.StartsWith(
                        "en",
                        StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(audio => audio.Bitrate)
                .FirstOrDefault()
                ?? audioStreams.GetWithHighestBitrate();

            var videoStream = streamManifest
                .GetVideoOnlyStreams()
                .GetWithHighestVideoQuality();


            var videoFileName = $"source_video.{videoStream.Container.Name}";

            var temporaryVideoPath = Path.Combine(
                workDirectory,
                videoFileName
            );

            progress?.Report(
                "Downloading highest-quality video stream..."
            );
            
            var streamInfo = new IStreamInfo[] { audioStream, videoStream };
            
            await _youtube.Videos.DownloadAsync(
                streamInfo,
                new ConversionRequestBuilder(temporaryVideoPath)
                    .SetPreset(ConversionPreset.UltraFast)
                    .Build(),
                downloadProgress,
                cancellationToken
            );


            // await _youtube.Videos.Streams.DownloadAsync(
            //     videoStream,
            //     temporaryVideoPath,
            //     null,
            //     cancellationToken
            // );

            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(temporaryVideoPath) ||
                new FileInfo(temporaryVideoPath).Length == 0)
            {
                throw new InvalidOperationException(
                    "The downloaded video was not created or is empty."
                );
            }

            if (keepDownloadedVideo)
            {
                progress?.Report(
                    "Saving downloaded video to output folder..."
                );

                var retainedVideoPath = Path.Combine(
                    outputDirectory,
                    videoFileName
                );

                await CopyFileAtomicallyAsync(
                    temporaryVideoPath,
                    retainedVideoPath,
                    cancellationToken
                );
            }
            // end here

            // -------------------------------------------------
            // FRAME EXTRACTION
            // -------------------------------------------------

            var videoDuration = TimeSpan.Zero;
            if (captures.Count > 0)
            {
                videoDuration =
                    (await FFProbe.AnalyseAsync(temporaryVideoPath)).Duration;

                if (videoDuration <= TimeSpan.Zero)
                {
                    throw new InvalidOperationException(
                        "FFprobe could not determine the downloaded video's duration."
                    );
                }
            }

            for (int i = 0; i < captures.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var capture = captures[i];
                if (capture.Timestamp >= videoDuration)
                {
                    progress?.Report(
                        $"Skipping frame at {capture.Timestamp}; "
                        + "the timestamp is outside the downloaded video."
                    );
                    continue;
                }

                var timestampLabel =
                    $"{(int)capture.Timestamp.TotalHours:D2}_"
                    + $"{capture.Timestamp.Minutes:D2}_"
                    + $"{capture.Timestamp.Seconds:D2}";

                var fileName =
                    $"frame_{timestampLabel}_{i + 1:D3}.jpg";

                var outputPath = Path.Combine(
                    outputDirectory,
                    "assets",
                    fileName
                );

                progress?.Report(
                    $"Extracting frame {i + 1}/{captures.Count}: "
                    + capture.Timestamp
                );

                await ExtractFrameAsync(
                    temporaryVideoPath,
                    outputPath,
                    capture.Timestamp,
                    cancellationToken
                );

                capture.FileName = fileName;

                capture.RelativePath =
                    $"./assets/{fileName}";

                capture.IsCaptured = true;
            }

            // -------------------------------------------------
            // REPLACE MARKDOWN PLACEHOLDERS
            // -------------------------------------------------

            var enrichedMarkdown = FramePlaceholderRegex.Replace(
                markdown,
                match =>
                {
                    if (!capturesByPlaceholder.TryGetValue(
                            match.Index,
                            out var capture))
                        return match.Value;

                    if (!capture.IsCaptured)
                        return match.Value;

                    var description = capture.Description
                        .Replace("\\", "\\\\")
                        .Replace("[", "\\[")
                        .Replace("]", "\\]");

                    return
                        $"![{description}]({capture.RelativePath})";
                }
            );

            return enrichedMarkdown;
        }
        finally
        {
            progress?.Report(
                "Cleaning temporary video files..."
            );

            TryDeleteDirectory(workDirectory);
        }
    }

    // ---------------------------------------------------------
    // EXTRACT INDIVIDUAL FRAME USING FFMPEGCORE
    // ---------------------------------------------------------

    private static async Task ExtractFrameAsync(
        string inputPath,
        string outputPath,
        TimeSpan timestamp,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(inputPath))
        {
            throw new FileNotFoundException(
                "Temporary video file was not found.",
                inputPath
            );
        }

        var temporaryOutput = outputPath + ".tmp.jpg";

        try
        {
            await FFMpegArguments
                .FromFileInput(inputPath)
                .OutputToFile(
                    temporaryOutput,
                    true,
                    options => options
                        .Seek(timestamp)
                        .WithVideoCodec("mjpeg")
                        .WithFrameOutputCount(1)
                        .ForceFormat("image2")
                )
                .ProcessAsynchronously(true, null);

            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(temporaryOutput) ||
                new FileInfo(temporaryOutput).Length == 0)
            {
                throw new InvalidOperationException(
                    $"FFmpeg failed to extract frame at {timestamp}."
                );
            }

            File.Move(
                temporaryOutput,
                outputPath,
                overwrite: true
            );
        }
        finally
        {
            TryDeleteFile(temporaryOutput);
        }
    }



    // ---------------------------------------------------------
    // Make video available for download if the user wants to keep it
    // ---------------------------------------------------------
    private static async Task CopyFileAtomicallyAsync(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        var temporaryPath =
            destinationPath
            + "."
            + Guid.NewGuid().ToString("N")
            + ".tmp";

        try
        {
            await using (var source = new FileStream(
                sourcePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true))
            {
                await using (var destination = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true))
                {
                    await source.CopyToAsync(
                        destination,
                        cancellationToken
                    );

                    await destination.FlushAsync(
                        cancellationToken
                    );
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            File.Move(
                temporaryPath,
                destinationPath,
                overwrite: true
            );
        }
        finally
        {
            TryDeleteFile(temporaryPath);
        }
    }



    // ---------------------------------------------------------
    // CLEANUP
    // ---------------------------------------------------------

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(
                    path,
                    recursive: true
                );
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}