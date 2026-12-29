using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;


using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using YouTubeStudyGuide.Models;
using YouTubeStudyGuide.Services;
using YouTubeStudyGuide.Services.AI;

namespace YouTubeStudyGuide.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly TranscriptService _transcriptService;

    private readonly MediaProcessorService _mediaProcessor;

    private readonly ExportService _exportService;

    private readonly SettingsService _settingsService;

    private readonly ISecretStore _secretStore;

    private readonly AiStudyGuideGeneratorFactory _aiFactory;

    private readonly HttpClient _httpClient;

    private readonly StringBuilder _logBuilder = new();

    private CancellationTokenSource? _cancellationTokenSource;

    private VideoInfo? _videoInfo;

    private TranscriptResult? _transcript;

    private string? _htmlPath;

    private string? _transcriptPath;

    private readonly GeminiModelCatalogService _geminiCatalog = new();

    public ObservableCollection<GeminiModelInfo> GeminiModels { get; } = new();

    [ObservableProperty]
    private GeminiModelInfo? selectedGeminiModel;

    [ObservableProperty]
    private bool isLoadingGeminiModels;

    public ObservableCollection<AiProviderOption> Providers { get; } =
    [
        new()
        {
            Value = AiProvider.Gemini,
            Name = "Google Gemini"
        },
        new()
        {
            Value = AiProvider.OpenAI,
            Name = "OpenAI"
        },
        new()
        {
            Value = AiProvider.CustomOpenAICompatible,
            Name = "Custom / Groq / Ollama"
        }
    ];

    public ObservableCollection<CaptionLanguage> CaptionLanguages
    {
        get;
    } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string videoUrl = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string videoTitle = "No video selected";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string videoAuthor = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string videoDuration = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private Bitmap? thumbnail;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private CaptionLanguage? selectedCaptionLanguage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private AiProviderOption? selectedProviderOption;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string apiKey = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string modelName = "gemini-2.5-flash";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string customBaseUrl =
        "http://localhost:11434/v1";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool saveKeysLocally;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool exportCleanedTranscript = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool generateStudyGuide = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool captureScreenshots = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool keepDownloadedVideo;






    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string outputDirectory =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments
            ),
            "YouTubeStudyGuides"
        );

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private double progressValue;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string statusMessage = "Ready.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string statusLog = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private string resultMessage = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool hasVideoInfo;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool hasOutput;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private int timestampIntervalSeconds = 75;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private int maximumFrames = 30;

    public MainWindowViewModel(
        TranscriptService transcriptService,
        MediaProcessorService mediaProcessor,
        ExportService exportService,
        SettingsService settingsService,
        ISecretStore secretStore,
        AiStudyGuideGeneratorFactory aiFactory,
        HttpClient httpClient)
    {
        _transcriptService = transcriptService;

        _mediaProcessor = mediaProcessor;

        _exportService = exportService;

        _settingsService = settingsService;

        _secretStore = secretStore;

        _aiFactory = aiFactory;

        _httpClient = httpClient;

        SelectedProviderOption = Providers[0];
    }

    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------

    public async Task InitializeAsync()
    {
        try
        {
            var settings = await _settingsService.LoadAsync();

            SelectedProviderOption = Providers.First(
                provider => provider.Value == settings.SelectedProvider
            );

            ModelName = settings.SelectedProvider switch
            {
                AiProvider.Gemini => settings.GeminiModel,

                AiProvider.OpenAI => settings.OpenAiModel,

                _ => settings.CustomModel
            };

            CustomBaseUrl = settings.CustomBaseUrl;

            SaveKeysLocally = settings.SaveKeysLocally;

            OutputDirectory = string.IsNullOrWhiteSpace(
                settings.LastOutputDirectory)
                    ? settings.Workflow.OutputDirectory
                    : settings.LastOutputDirectory;

            ExportCleanedTranscript =
                settings.Workflow.ExportCleanedTranscript;

            GenerateStudyGuide =
                settings.Workflow.GenerateStudyGuide;

            CaptureScreenshots =
                settings.Workflow.CaptureScreenshots;
            
            KeepDownloadedVideo =
                settings.Workflow.KeepDownloadedVideo;

            TimestampIntervalSeconds =
                settings.Workflow.TimestampIntervalSeconds;

            MaximumFrames =
                settings.Workflow.MaximumFrames;

            await LoadSavedKeyAsync();

            AppendLog("Application initialized.");
        }
        catch (Exception exception)
        {
            AppendLog(
                $"Settings initialization warning: {exception.Message}"
            );
        }
    }

    // ---------------------------------------------------------
    // FETCH VIDEO INFORMATION
    // ---------------------------------------------------------

    [RelayCommand(CanExecute = nameof(CanStartOperation))]
    private async Task FetchInfoAsync()
    {
        try
        {
            IsBusy = true;

            StatusMessage = "Fetching YouTube information...";

            AppendLog("Validating YouTube URL...");

            if (!_transcriptService.IsValidYouTubeUrl(VideoUrl))
            {
                throw new ArgumentException(
                    "Please enter a valid YouTube video URL."
                );
            }

            using var cancellation = new CancellationTokenSource(
                TimeSpan.FromMinutes(2)
            );

            _videoInfo = await _transcriptService.GetVideoInfoAsync(
                VideoUrl,
                cancellation.Token
            );

            VideoTitle = _videoInfo.Title;

            VideoAuthor = _videoInfo.Author;

            VideoDuration = _videoInfo.FormattedDuration;

            CaptionLanguages.Clear();

            foreach (var language in _videoInfo.AvailableLanguages)
            {
                CaptionLanguages.Add(language);
            }

            SelectedCaptionLanguage =
                _transcriptService.SelectPreferredLanguage(
                    CaptionLanguages.ToList(),
                    "en",
                    preferManual: true
                );

            HasVideoInfo = true;

            if (!string.IsNullOrWhiteSpace(
                _videoInfo.ThumbnailUrl))
            {
                try
                {
                    await using var stream =
                        await _httpClient.GetStreamAsync(
                            _videoInfo.ThumbnailUrl,
                            cancellation.Token
                        );

                    Thumbnail = new Bitmap(stream);
                }
                catch
                {
                    AppendLog(
                        "Thumbnail could not be downloaded."
                    );
                }
            }

            AppendLog(
                $"Video found: {_videoInfo.Title}"
            );

            AppendLog(
                $"Caption tracks: {CaptionLanguages.Count}"
            );

            StatusMessage = "Video information retrieved.";
        }
        catch (Exception exception)
        {
            StatusMessage = "Unable to fetch video information.";

            AppendLog($"ERROR: {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ---------------------------------------------------------
    // COMPLETE WORKFLOW
    // ---------------------------------------------------------

    [RelayCommand(CanExecute = nameof(CanStartOperation))]
    private async Task RunAsync()
    {
        if (_videoInfo is null)
        {
            StatusMessage = "Fetch video information first.";
            return;
        }

        if (!ExportCleanedTranscript && !GenerateStudyGuide)
        {
            StatusMessage =
                "Select at least one export operation.";

            return;
        }

        if (SelectedCaptionLanguage is null)
        {
            StatusMessage =
                "This video has no usable caption language.";

            return;
        }

        if (GenerateStudyGuide &&
            string.IsNullOrWhiteSpace(ModelName))
        {
            StatusMessage = "Model name is required.";
            return;
        }

        _cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            _cancellationTokenSource.Token;

        try
        {
            IsBusy = true;

            HasOutput = false;

            ProgressValue = 0;

            ResultMessage = string.Empty;

            var progress = new Progress<string>(
                message =>
                {
                    AppendLog(message);

                    StatusMessage = message;
                }
            );

            Directory.CreateDirectory(OutputDirectory);

            // -------------------------------------------------
            // STEP 1: TRANSCRIPT EXTRACTION
            // -------------------------------------------------

            ReportProgress(10);

            AppendLog("STEP 1: Extracting captions...");

            _transcript =
                await _transcriptService.GetTranscriptAsync(
                    _videoInfo,
                    SelectedCaptionLanguage,
                    TimestampIntervalSeconds,
                    cancellationToken
                );

            AppendLog(
                $"Transcript extracted: {_transcript.WordCount} words."
            );

            // -------------------------------------------------
            // STEP 2: TRANSCRIPT EXPORT
            // -------------------------------------------------

            if (ExportCleanedTranscript)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ReportProgress(25);

                AppendLog("STEP 2: Exporting clean transcript...");

                _transcriptPath =
                    await _transcriptService.ExportTranscriptAsync(
                        _transcript,
                        OutputDirectory,
                        cancellationToken
                    );

                AppendLog(
                    $"Transcript saved: {_transcriptPath}"
                );
            }

            // -------------------------------------------------
            // STEP 3: AI STUDY GUIDE
            // -------------------------------------------------

            if (GenerateStudyGuide)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ReportProgress(35);

                AppendLog("STEP 3: Preparing AI provider...");

                var provider =
                    SelectedProviderOption?.Value
                    ?? AiProvider.Gemini;

                var keyName = provider.ToString();

                var activeApiKey = ApiKey;

                if (SaveKeysLocally)
                {
                    if (!string.IsNullOrWhiteSpace(activeApiKey))
                    {
                        await _secretStore.SaveAsync(
                            keyName,
                            activeApiKey,
                            cancellationToken
                        );
                    }
                    else
                    {
                        activeApiKey =
                            await _secretStore.GetAsync(
                                keyName,
                                cancellationToken
                            ) ?? string.Empty;
                    }
                }

                if (string.IsNullOrWhiteSpace(activeApiKey))
                {
                    throw new InvalidOperationException(
                        "Please provide a valid API key."
                    );
                }

                var options = new AiRequestOptions
                {
                    Provider = provider,

                    ApiKey = activeApiKey,

                    Model = ModelName.Trim(),

                    BaseUrl = provider switch
                    {
                        AiProvider.Gemini =>
                            "https://generativelanguage.googleapis.com",

                        AiProvider.OpenAI =>
                            "https://api.openai.com/v1",

                        _ => CustomBaseUrl.Trim()
                    },

                    MaximumChunkCharacters = 18000,

                    MaximumOutputTokens = 12000,

                    Temperature = 0.3
                };
                // Instead of using a hardcoded model name, use:
                if (SelectedGeminiModel is not null && provider == AiProvider.Gemini)
                {
                    options.Model = SelectedGeminiModel.ModelId;
                }
                else
                {
                    StatusMessage = "Please select a Gemini model.";
                    return;
                }
                string modeLId = SelectedGeminiModel?.ModelId ?? "gemini-3.8-flash";

                // options = new AiRequestOptions
                // {

                //     Model = modeLId,
                //     Provider = provider,

                // };

                var generator = _aiFactory.Create(provider);

                AppendLog(
                    $"Selected provider: {provider}"
                );

                AppendLog(
                    $"Selected model: {options.Model}"
                );

                var guide = await generator.GenerateStudyGuideAsync(
                    _transcript,
                    options,
                    progress,
                    cancellationToken
                );

                cancellationToken.ThrowIfCancellationRequested();

                // -------------------------------------------------
                // STEP 4: MEDIA PROCESSING
                // -------------------------------------------------

                var videoDirectory = Path.Combine(
                    OutputDirectory,
                    FileNameHelper.Sanitize(_videoInfo.Title)
                );

                Directory.CreateDirectory(videoDirectory);

                if (CaptureScreenshots)
                {
                    ReportProgress(75);

                    AppendLog(
                        "STEP 4: Extracting video screenshots..."
                    );

                    guide = await _mediaProcessor.ProcessFramesAsync(
                        guide,
                        _videoInfo.Id,
                        videoDirectory,
                        MaximumFrames,
                        progress,
                        keepDownloadedVideo: KeepDownloadedVideo,
                        cancellationToken
                    );
                }

                cancellationToken.ThrowIfCancellationRequested();

                // -------------------------------------------------
                // STEP 5: DOCUMENT EXPORT
                // -------------------------------------------------

                ReportProgress(90);

                AppendLog("STEP 5: Rendering Markdown and HTML...");

                var paths =
                    await _exportService.ExportStudyGuideAsync(
                        _videoInfo,
                        guide,
                        OutputDirectory,
                        cancellationToken
                    );

                _htmlPath = paths.HtmlPath;

                AppendLog(
                    $"Markdown: {paths.MarkdownPath}"
                );

                AppendLog(
                    $"HTML: {paths.HtmlPath}"
                );

                ReportProgress(100);

                ResultMessage =
                    "Study guide successfully generated.";

                HasOutput = true;

                StatusMessage = "Completed successfully.";

                AppendLog("WORKFLOW COMPLETED.");
            }
            else
            {
                ReportProgress(100);

                ResultMessage =
                    "Transcript successfully exported.";

                HasOutput = true;

                StatusMessage = "Completed successfully.";

                AppendLog("TRANSCRIPT EXPORT COMPLETED.");
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Operation cancelled.";

            AppendLog("Operation cancelled by user.");
        }
        catch (Exception exception)
        {
            StatusMessage = "Processing failed.";

            AppendLog(
                $"ERROR: {exception.GetType().Name}: {exception.Message}"
            );
        }
        finally
        {
            IsBusy = false;

            _cancellationTokenSource?.Dispose();

            _cancellationTokenSource = null;
        }
    }

    // ---------------------------------------------------------
    // CANCELLATION
    // ---------------------------------------------------------

    [RelayCommand]
    private void Cancel()
    {
        if (_cancellationTokenSource is null)
            return;

        StatusMessage = "Cancelling...";

        _cancellationTokenSource.Cancel();
    }

    // ---------------------------------------------------------
    // OPEN OUTPUT FOLDER
    // ---------------------------------------------------------

    [RelayCommand]
    private void OpenOutputFolder()
    {
        if (!Directory.Exists(OutputDirectory))
            return;

        OpenExternal(OutputDirectory);
    }

    // ---------------------------------------------------------
    // OPEN HTML GUIDE
    // ---------------------------------------------------------

    [RelayCommand]
    private void OpenHtmlGuide()
    {
        if (string.IsNullOrWhiteSpace(_htmlPath))
            return;

        if (!File.Exists(_htmlPath))
            return;

        OpenExternal(_htmlPath);
    }

    // ---------------------------------------------------------
    // COPY TRANSCRIPT
    // ---------------------------------------------------------

    [RelayCommand]
    private async Task CopyTranscriptAsync()
    {
        if (_transcript is null)
        {
            StatusMessage = "No transcript available.";
            return;
        }

        var lifetime = Application.Current?
            .ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime;

        var window = lifetime?.MainWindow;

        var topLevel = window is null
            ? null
            : TopLevel.GetTopLevel(window);

        var clipboard = topLevel?.Clipboard;

        if (clipboard is null)
        {
            StatusMessage = "Clipboard is unavailable.";
            return;
        }

        await clipboard.SetTextAsync(
            _transcript.CleanText
        );

        StatusMessage = "Transcript copied to clipboard.";

        AppendLog("Transcript copied.");
    }

    // ---------------------------------------------------------
    // SAVE SETTINGS
    // ---------------------------------------------------------

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        try
        {
            var provider =
                SelectedProviderOption?.Value
                ?? AiProvider.Gemini;

            var settings = new AppSettings
            {
                SelectedProvider = provider,

                GeminiModel = provider == AiProvider.Gemini
                    ? ModelName
                    : "gemini-2.5-flash",

                OpenAiModel = provider == AiProvider.OpenAI
                    ? ModelName
                    : "gpt-4o",

                CustomModel = provider == AiProvider.CustomOpenAICompatible
                    ? ModelName
                    : "llama3",

                CustomBaseUrl = CustomBaseUrl,

                SaveKeysLocally = SaveKeysLocally,

                LastOutputDirectory = OutputDirectory,

                Workflow = new WorkflowOptions
                {
                    ExportCleanedTranscript =
                        ExportCleanedTranscript,

                    GenerateStudyGuide =
                        GenerateStudyGuide,

                    CaptureScreenshots =
                        CaptureScreenshots,
                    KeepDownloadedVideo =
                        KeepDownloadedVideo,

                    OutputDirectory =
                        OutputDirectory,

                    TimestampIntervalSeconds =
                        TimestampIntervalSeconds,

                    MaximumFrames =
                        MaximumFrames
                }
            };

            await _settingsService.SaveAsync(settings);

            if (SaveKeysLocally &&
                !string.IsNullOrWhiteSpace(ApiKey))
            {
                await _secretStore.SaveAsync(
                    provider.ToString(),
                    ApiKey
                );
            }

            StatusMessage = "Settings saved.";

            AppendLog("Settings saved successfully.");
        }
        catch (Exception exception)
        {
            StatusMessage = "Unable to save settings.";

            AppendLog(exception.Message);
        }
    }

    // ---------------------------------------------------------
    // PROVIDER KEY LOADING
    // ---------------------------------------------------------

    private async Task LoadSavedKeyAsync()
    {
        if (!SaveKeysLocally ||
            SelectedProviderOption is null)
        {
            return;
        }

        try
        {
            ApiKey = await _secretStore.GetAsync(
                SelectedProviderOption.Value.ToString()
            ) ?? string.Empty;
        }
        catch (Exception exception)
        {
            AppendLog(
                $"Credential storage warning: {exception.Message}"
            );
        }
    }

    partial void OnSelectedProviderOptionChanged(
        AiProviderOption? value)
    {
        if (value is null)
            return;

        ModelName = value.Value switch
        {
            AiProvider.Gemini => "gemini-2.5-flash",

            AiProvider.OpenAI => "gpt-4o",

            _ => "llama3"
        };

        ApiKey = string.Empty;

        if (SaveKeysLocally)
            _ = LoadSavedKeyAsync();
    }

    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------

    private bool CanStartOperation()
    {
        return !IsBusy;
    }

    private void ReportProgress(double value)
    {
        ProgressValue = Math.Clamp(value, 0, 100);
    }

    private void AppendLog(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            _logBuilder.AppendLine(
                $"[{DateTime.Now:HH:mm:ss}] {message}"
            );

            StatusLog = _logBuilder.ToString();
        });
    }

    private static void OpenExternal(string path)
    {
        Process.Start(
            new ProcessStartInfo
            {
                FileName = path,

                UseShellExecute = true
            }
        );
    }

    [RelayCommand]
    private async Task LoadGeminiModelsAsync()
    {
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            StatusMessage = "Please enter your Gemini API key first.";
            return;
        }

        try
        {
            IsLoadingGeminiModels = true;
            StatusMessage = "Loading available Gemini models...";

            var models = await _geminiCatalog.GetModelsAsync(ApiKey);

            GeminiModels.Clear();

            foreach (var model in models)
                GeminiModels.Add(model);

            SelectedGeminiModel = GeminiModels.FirstOrDefault();

            StatusMessage = models.Count > 0
                ? $"Successfully loaded {models.Count} Gemini models."
                : "No compatible Gemini models were found.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Unable to load Gemini models: {ex.Message}";
        }
        finally
        {
            IsLoadingGeminiModels = false;
        }
    }
}