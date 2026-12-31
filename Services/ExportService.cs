// عملية التصدير وخاصة قالب ملف ال HTML علشان نقدر نعمل ملف HTML من الماركداون
// بفكر في فصل قالب HTML في ملف منفصل علشان يكون سهل التعديل عليه بعدين
// في عملية التطوير القادمة  أو اللي هيشتغل عليه يبقى يفكر معانا في الفصل وعمل ملف HTML template منفصل

using System.Net;
using System.Text;
using System.Text.RegularExpressions;

using Markdig;
using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services;

public sealed class ExportService
{
    private static readonly Regex NumericHeadingPrefixRegex = new(
        @"^(?<hash>#{1,6}\s+)(?:\d{1,3}[tT]?)(?:[._-]\d+)*(?:[.)])?(?=\s|$)[\s.:_-]+",
        RegexOptions.Compiled | RegexOptions.Multiline
    );

    private static readonly Regex NumericLinkTextPrefixRegex = new(
        @"^(?:\d{1,3}[tT]?)(?:[._-]\d+)*(?:[.)])?(?=\s|$)[\s.:_-]+",
        RegexOptions.Compiled
    );

    private static readonly Regex FragmentLinkRegex = new(
        @"\[([^\]]+)\]\(#([^)]+)\)",
        RegexOptions.Compiled
    );

    private static readonly Regex NumericFragmentPrefixRegex = new(
        @"^(?:\d{1,3}[tT]?)(?:[-_.]\d+)*(?:[-_.])?",
        RegexOptions.Compiled
    );

    private readonly MarkdownPipeline _markdownPipeline;

    public ExportService()
    {
        _markdownPipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseAutoIdentifiers()
            .DisableHtml()
            .Build();
    }

    // ---------------------------------------------------------
    // EXPORT COMPLETE STUDY GUIDE
    // ---------------------------------------------------------

    public async Task<(string MarkdownPath, string HtmlPath)>
        ExportStudyGuideAsync(
            VideoInfo video,
            string markdown,
            string outputDirectory,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(video);

        if (string.IsNullOrWhiteSpace(markdown))
        {
            throw new ArgumentException(
                "Study guide content cannot be empty.",
                nameof(markdown)
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        var folderName = FileNameHelper.Sanitize(
            video.Title
        );

        var videoDirectory = Path.Combine(
            outputDirectory,
            folderName
        );

        Directory.CreateDirectory(videoDirectory);

        var markdownPath = Path.Combine(
            videoDirectory,
            $"{folderName}_StudyGuide.md"
        );

        var htmlPath = Path.Combine(
            videoDirectory,
            $"{folderName}_StudyGuide.html"
        );

        // -----------------------------------------------------
        // MARKDOWN
        // -----------------------------------------------------

        var normalizedMarkdown = NormalizeStudyGuideMarkdown(markdown);

        await WriteAtomicallyAsync(
            markdownPath,
            normalizedMarkdown,
            cancellationToken
        );

        cancellationToken.ThrowIfCancellationRequested();

        // -----------------------------------------------------
        // HTML
        // -----------------------------------------------------

        var html = GenerateHtml(
            video,
            normalizedMarkdown
        );

        await WriteAtomicallyAsync(
            htmlPath,
            html,
            cancellationToken
        );

        return (
            markdownPath,
            htmlPath
        );
    }

    // ---------------------------------------------------------
    // MARKDOWN TO HTML
    // ---------------------------------------------------------

    private string GenerateHtml(
        VideoInfo video,
        string markdown)
    {
        var renderedMarkdown = Markdown.ToHtml(
            markdown,
            _markdownPipeline
        );

        var safeTitle = WebUtility.HtmlEncode(
            video.Title
        );

        var safeAuthor = WebUtility.HtmlEncode(
            video.Author
        );

        var safeVideoUrl = WebUtility.HtmlEncode(
            video.Url
        );

        var generatedDate = DateTime.Now.ToString(
            "yyyy-MM-dd HH:mm"
        );

        return $$"""
        <!DOCTYPE html>
        <html lang="en" dir="auto">

        <head>

            <meta charset="UTF-8">

            <meta name="viewport"
                  content="width=device-width, initial-scale=1.0">

            <meta name="color-scheme"
                  content="light">

            <title>{{safeTitle}} - Study Guide</title>

            <meta name="description"
                  content="AI-generated educational study guide.">

            <!-- Google Fonts -->

            <link rel="preconnect"
                  href="https://fonts.googleapis.com">

            <link rel="preconnect"
                  href="https://fonts.gstatic.com"
                  crossorigin>

            <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700;800&family=Noto+Sans+Arabic:wght@400;500;600;700;800&display=swap"
                  rel="stylesheet">

            <!-- Highlight.js -->

            <link rel="stylesheet"
                  href="https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.11.1/styles/github-dark.min.css">

            <script src="https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.11.1/highlight.min.js"></script>

            <style>

                :root {
                    color-scheme: light;

                    --primary: #2563eb;
                    --primary-dark: #1e40af;

                    --background: #f1f5f9;
                    --surface: #ffffff;

                    --text: #1e293b;
                    --muted: #64748b;

                    --border: #e2e8f0;

                    --code-background: #0f172a;

                    --radius: 12px;
                }

                * {
                    box-sizing: border-box;
                }

                html {
                    scroll-behavior: smooth;
                }

                body {
                    margin: 0;

                    background: var(--background);

                    color: var(--text);

                    font-family:
                        'Inter',
                        'Noto Sans Arabic',
                        sans-serif;

                    line-height: 1.85;

                    direction: auto;

                    unicode-bidi: plaintext;
                }

                .container {
                    max-width: 1050px;

                    margin: 40px auto;

                    padding: 0 24px;
                }

                .header {
                    background: linear-gradient(
                        135deg,
                        #172554,
                        #1d4ed8
                    );

                    color: white;

                    padding: 45px;

                    border-radius: 18px;

                    margin-bottom: 25px;

                    box-shadow:
                        0 15px 35px rgba(15, 23, 42, 0.12);
                }

                .header h1 {
                    font-size: clamp(26px, 4vw, 38px);

                    line-height: 1.4;

                    margin: 0 0 15px;
                }

                .header p {
                    color: #dbeafe;

                    margin: 5px 0;
                }

                .header a {
                    color: #bfdbfe;
                }

                .content {
                    background: var(--surface);

                    padding: 45px;

                    border: 1px solid var(--border);

                    border-radius: var(--radius);

                    box-shadow:
                        0 5px 20px rgba(15, 23, 42, 0.04);
                }

                h1, h2, h3, h4 {
                    color: #0f172a;

                    line-height: 1.5;

                    margin-top: 1.8em;

                    unicode-bidi: plaintext;
                }

                h1 {
                    font-size: 2rem;

                    border-bottom: 2px solid var(--border);

                    padding-bottom: 12px;
                }

                h2 {
                    font-size: 1.55rem;

                    margin-top: 2.2em;

                    padding: 13px 18px;

                    border: 0;

                    border-inline-start:
                        5px solid var(--primary);

                    border-radius:
                        0 10px 10px 0;

                    background:
                        linear-gradient(
                            90deg,
                            #dbeafe,
                            #f8fafc
                        );
                }

                h3 {
                    font-size: 1.2rem;

                    color: var(--primary-dark);

                    padding-inline-start: 13px;

                    border-inline-start:
                        3px solid #60a5fa;
                }

                p, li, blockquote, td, th {
                    unicode-bidi: plaintext;
                }

                p {
                    margin: 1em 0;
                }

                a {
                    color: var(--primary);

                    text-decoration: none;
                }

                a:hover {
                    text-decoration: underline;
                }

                blockquote {
                    margin: 25px 0;

                    padding: 15px 22px;

                    border-inline-start: 4px solid var(--primary);

                    background: #eff6ff;

                    border-radius: 6px;
                }

                ul, ol {
                    padding-inline-start: 28px;
                }

                li {
                    margin: 7px 0;
                }

                table {
                    width: 100%;

                    border-collapse: collapse;

                    margin: 25px 0;

                    overflow-wrap: anywhere;
                }

                th, td {
                    border: 1px solid var(--border);

                    padding: 12px 15px;

                    text-align: start;
                }

                th {
                    background: #eff6ff;
                }

                tr:nth-child(even) {
                    background: #f8fafc;
                }

                pre {
                    background: var(--code-background);

                    padding: 22px;

                    border-radius: 10px;

                    overflow-x: auto;

                    direction: ltr;

                    text-align: left;

                    margin: 22px 0;
                }

                code {
                    font-family:
                        'JetBrains Mono',
                        'Consolas',
                        monospace;
                }

                pre code {
                    font-size: 0.9rem;

                    line-height: 1.7;
                }

                :not(pre) > code {
                    background: #e2e8f0;

                    padding: 3px 7px;

                    border-radius: 5px;

                    color: #be123c;

                    direction: ltr;

                    unicode-bidi: isolate;
                }

                img {
                    max-width: 100%;

                    height: auto;

                    display: block;

                    margin: 25px auto;

                    border-radius: 10px;

                    border: 1px solid var(--border);

                    box-shadow:
                        0 5px 20px rgba(15, 23, 42, 0.08);
                }

                figure {
                    margin: 25px 0;

                    text-align: center;
                }

                .mermaid {
                    direction: ltr;

                    text-align: center;

                    margin: 25px 0;

                    overflow-x: auto;
                }

                .footer {
                    text-align: center;

                    color: var(--muted);

                    padding: 25px;

                    font-size: 0.85rem;
                }

                @media(max-width: 700px) {

                    .container {
                        margin: 15px auto;

                        padding: 0 12px;
                    }

                    .header {
                        padding: 25px;
                    }

                    .content {
                        padding: 22px;
                    }

                    table {
                        display: block;

                        overflow-x: auto;
                    }
                }

                @media print {

                    @page {
                        size: A4;

                        margin: 18mm;
                    }

                    body {
                        background: white;

                        font-size: 10.5pt;
                    }

                    .container {
                        max-width: none;

                        margin: 0;

                        padding: 0;
                    }

                    .header {
                        background: white;

                        color: black;

                        border: 1px solid #ddd;

                        box-shadow: none;

                        padding: 20px;
                    }

                    .header p {
                        color: #444;
                    }

                    .content {
                        border: none;

                        box-shadow: none;

                        padding: 0;
                    }

                    pre {
                        white-space: pre-wrap;

                        overflow-wrap: anywhere;
                    }

                    img {
                        max-height: 450px;

                        object-fit: contain;

                        break-inside: avoid;
                    }

                    h1, h2, h3 {
                        break-after: avoid;
                    }

                    pre, table, blockquote {
                        break-inside: avoid;
                    }

                    a {
                        color: inherit;

                        text-decoration: none;
                    }
                }

            </style>

        </head>

        <body>

            <div class="container">

                <header class="header">

                    <h1>{{safeTitle}}</h1>

                    <p>
                        <strong>Author:</strong>
                        {{safeAuthor}}
                    </p>

                    <p>
                        <strong>Duration:</strong>
                        {{video.FormattedDuration}}
                    </p>

                    <p>
                        <strong>Generated:</strong>
                        {{generatedDate}}
                    </p>

                    <p>
                        <a href="{{safeVideoUrl}}">
                            Watch Original Video
                        </a>
                    </p>

                </header>

                <main class="content" dir="auto">

                    {{renderedMarkdown}}

                </main>

                <footer class="footer">

                    <p>
                        Generated with YouTube Study Guide Generator.
                    </p>

                    <p>
                        Educational material generated using AI.
                        Always verify important technical information.
                    </p>

                </footer>

            </div>

            <!-- Mermaid.js -->

            <script src="https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.min.js"></script>

            <script>

                document.addEventListener(
                    'DOMContentLoaded',
                    function () {

                        // Syntax highlighting

                        document.querySelectorAll(
                            'pre code'
                        ).forEach((block) => {

                            if (
                                block.classList.contains(
                                    'language-mermaid'
                                )
                            ) {

                                const container =
                                    document.createElement('div');

                                container.className = 'mermaid';

                                container.textContent =
                                    block.textContent;

                                block.parentElement.replaceWith(
                                    container
                                );

                            }

                        });

                        if (window.hljs) {
                            hljs.highlightAll();
                        }

                        // Mermaid diagrams

                        if (window.mermaid) {

                            mermaid.initialize({

                                startOnLoad: true,

                                theme: 'default',

                                securityLevel: 'strict',

                                flowchart: {
                                    htmlLabels: false,
                                    curve: 'basis'
                                }

                            });

                            mermaid.run();

                        }

                    }
                );

            </script>

        </body>

        </html>
        """;
    }

    private static string NormalizeStudyGuideMarkdown(string markdown)
    {
        var normalized = NumericHeadingPrefixRegex.Replace(
            markdown,
            "${hash}"
        );

        return FragmentLinkRegex.Replace(
            normalized,
            match =>
            {
                var linkText = NumericLinkTextPrefixRegex.Replace(
                    match.Groups[1].Value,
                    string.Empty
                );

                var fragment = NumericFragmentPrefixRegex.Replace(
                    match.Groups[2].Value,
                    string.Empty,
                    1
                );

                return $"[{linkText}](#{fragment})";
            }
        );
    }

    // ---------------------------------------------------------
    // ATOMIC FILE WRITING
    // ---------------------------------------------------------

    private static async Task WriteAtomicallyAsync(
        string destinationPath,
        string content,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(
            destinationPath
        );

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Invalid output file path."
            );
        }

        Directory.CreateDirectory(directory);

        var temporaryPath =
            destinationPath + "." +
            Guid.NewGuid().ToString("N") +
            ".tmp";

        try
        {
            await File.WriteAllTextAsync(
                temporaryPath,
                content,
                new UTF8Encoding(false),
                cancellationToken
            );

            cancellationToken.ThrowIfCancellationRequested();

            File.Move(
                temporaryPath,
                destinationPath,
                overwrite: true
            );
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            throw;
        }
    }
}