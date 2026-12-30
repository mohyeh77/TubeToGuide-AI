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

    private readonly GeminiModelCatalogService _geminiCatalog;

    private readonly OpenRouterModelCatalogService _openRouterCatalog;

    [ObservableProperty]
    private AiModelInfo? selectedModel;

    [ObservableProperty]
    private bool isLoadingModels;

    [ObservableProperty]
    private string modelCatalogStatus = string.Empty;

    [ObservableProperty]
    private bool isCatalogProvider;

    [ObservableProperty]
    private bool isCustomProvider;

    public ObservableCollection<AiModelInfo> AvailableModels { get; } = new();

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
        },
        new()
        {
            Value = AiProvider.OpenRouter,
            Name = "OpenRouter"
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
    private double downloadProgressValue;

    [ObservableProperty]
    private bool isDownloadInProgress;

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
        HttpClient httpClient,
        GeminiModelCatalogService geminiCatalog,
        OpenRouterModelCatalogService openRouterCatalog)
    {
        _transcriptService = transcriptService;

        _mediaProcessor = mediaProcessor;

        _exportService = exportService;

        _settingsService = settingsService;

        _secretStore = secretStore;

        _aiFactory = aiFactory;

        _httpClient = httpClient;

        _geminiCatalog = geminiCatalog;

        _openRouterCatalog = openRouterCatalog;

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

                AiProvider.OpenRouter => settings.OpenRouterModel,

                _ => settings.CustomModel
            };

            IsCatalogProvider =
                settings.SelectedProvider is AiProvider.Gemini or AiProvider.OpenRouter;
            IsCustomProvider =
                settings.SelectedProvider == AiProvider.CustomOpenAICompatible;

            CustomBaseUrl = settings.CustomBaseUrl;

            SaveKeysLocally = true;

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

        if (!ExportCleanedTranscript &&
            !GenerateStudyGuide &&
            !KeepDownloadedVideo)
        {
            StatusMessage =
                "Select at least one export operation.";

            return;
        }

        if ((ExportCleanedTranscript || GenerateStudyGuide) &&
            SelectedCaptionLanguage is null)
        {
            StatusMessage =
                "This video has no usable caption language.";

            return;
        }

        if (GenerateStudyGuide &&
            (string.IsNullOrWhiteSpace(ModelName) ||
             (IsCatalogProvider && SelectedModel is null)))
        {
            StatusMessage = IsCatalogProvider
                ? "Load and select a model before generating the study guide."
                : "Model name is required.";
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

            var downloadProgress = new Progress<double>(
                value =>
                {
                    DownloadProgressValue =
                        value <= 1 ? value * 100 : value;
                    IsDownloadInProgress = true;
                }
            );

            Directory.CreateDirectory(OutputDirectory);

            if (ExportCleanedTranscript || GenerateStudyGuide)
            {
                // -------------------------------------------------
                // STEP 1: TRANSCRIPT EXTRACTION
                // -------------------------------------------------

                ReportProgress(10);

                AppendLog("STEP 1: Extracting captions...");

                _transcript =
                    await _transcriptService.GetTranscriptAsync(
                        _videoInfo,
                        SelectedCaptionLanguage!,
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

                        AiProvider.OpenRouter =>
                            "https://openrouter.ai/api/v1",

                        _ => CustomBaseUrl.Trim()
                    },

                    MaximumChunkCharacters = 18000,

                    MaximumOutputTokens = 12000,

                    InputTokenLimit = SelectedModel?.InputTokenLimit ?? 0,

                    OutputTokenLimit = SelectedModel?.OutputTokenLimit ?? 0,

                    Temperature = 0.3
                };
                if (IsCatalogProvider)
                    options.Model = SelectedModel!.ModelId;

                var generator = _aiFactory.Create(provider);

                AppendLog(
                    $"Selected provider: {provider}"
                );

                AppendLog(
                    $"Selected model: {options.Model}"
                );

                var guide = await generator.GenerateStudyGuideAsync(
                    _transcript!,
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

                if (CaptureScreenshots || KeepDownloadedVideo)
                {
                    ReportProgress(75);

                    AppendLog(
                        CaptureScreenshots
                            ? "STEP 4: Downloading video and extracting screenshots..."
                            : "STEP 4: Downloading video..."
                    );

                    guide = await _mediaProcessor.ProcessFramesAsync(
                        guide,
                        _videoInfo.Id,
                        videoDirectory,
                        MaximumFrames,
                        progress,
                        keepDownloadedVideo: KeepDownloadedVideo,
                        cancellationToken,
                        captureFrames: CaptureScreenshots,
                        downloadProgress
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
                if (KeepDownloadedVideo)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    AppendLog("Downloading video for retention...");

                    var videoDirectory = Path.Combine(
                        OutputDirectory,
                        FileNameHelper.Sanitize(_videoInfo.Title)
                    );
                    Directory.CreateDirectory(videoDirectory);

                    await _mediaProcessor.ProcessFramesAsync(
                        string.Empty,
                        _videoInfo.Id,
                        videoDirectory,
                        MaximumFrames,
                        keepDownloadedVideo: true,
                        cancellationToken: cancellationToken,
                        captureFrames: false,
                        downloadProgress: downloadProgress
                    );
                }

                ReportProgress(100);

                ResultMessage = (ExportCleanedTranscript, KeepDownloadedVideo) switch
                {
                    (true, true) => "Transcript exported and video downloaded.",
                    (true, false) => "Transcript successfully exported.",
                    (false, true) => "Video successfully downloaded.",
                    _ => "Workflow completed."
                };

                HasOutput = true;

                StatusMessage = "Completed successfully.";

                AppendLog(
                    ExportCleanedTranscript
                        ? "TRANSCRIPT EXPORT COMPLETED."
                        : "VIDEO DOWNLOAD COMPLETED."
                );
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
            IsDownloadInProgress = false;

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

    [RelayCommand]
    private async Task BrowseOutputDirectoryAsync()
    {
        var lifetime = Application.Current?
            .ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        var window = lifetime?.MainWindow;
        var topLevel = window is null
            ? null
            : TopLevel.GetTopLevel(window);
        var storageProvider = topLevel?.StorageProvider;
        if (storageProvider is null)
        {
            StatusMessage = "Folder picker is unavailable.";
            return;
        }

        var folders = await storageProvider.OpenFolderPickerAsync(
            new Avalonia.Platform.Storage.FolderPickerOpenOptions
            {
                Title = "Select output directory",
                AllowMultiple = false
            });

        var selected = folders.FirstOrDefault();
        if (selected is null)
            return;

        OutputDirectory = selected.Path.LocalPath;
        StatusMessage = "Output directory selected.";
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
            var previousSettings = await _settingsService.LoadAsync();

            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                ApiKey = ApiKey.Trim();
                await _secretStore.SaveAsync(
                    provider.ToString(),
                    ApiKey
                );
                SaveKeysLocally = true;
            }

            var settings = new AppSettings
            {
                SelectedProvider = provider,

                GeminiModel = provider == AiProvider.Gemini
                    ? ModelName
                    : previousSettings.GeminiModel,

                OpenRouterModel = provider == AiProvider.OpenRouter
                    ? ModelName
                    : previousSettings.OpenRouterModel,

                OpenAiModel = provider == AiProvider.OpenAI
                    ? ModelName
                    : previousSettings.OpenAiModel,

                CustomModel = provider == AiProvider.CustomOpenAICompatible
                    ? ModelName
                    : previousSettings.CustomModel,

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

    private async Task LoadSavedKeyAsync(
        AiProviderOption? providerOption = null)
    {
        var provider = providerOption ?? SelectedProviderOption;
        if (!SaveKeysLocally || provider is null)
        {
            return;
        }

        try
        {
            var savedKey = await _secretStore.GetAsync(
                provider.Value.ToString()
            );

            if (SelectedProviderOption?.Value == provider.Value &&
                string.IsNullOrWhiteSpace(ApiKey))
            {
                ApiKey = savedKey ?? string.Empty;
            }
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

        SelectedModel = null;
        AvailableModels.Clear();
        ModelCatalogStatus = string.Empty;

        IsCatalogProvider =
            value.Value is AiProvider.Gemini or AiProvider.OpenRouter;
        IsCustomProvider =
            value.Value == AiProvider.CustomOpenAICompatible;

        ModelName = value.Value switch
        {
            AiProvider.Gemini => "gemini-2.5-flash",

            AiProvider.OpenAI => "gpt-4o",

            AiProvider.OpenRouter => "google/gemini-2.5-flash",

            _ => "llama3"
        };

        ApiKey = string.Empty;

        if (SaveKeysLocally)
            _ = LoadSavedKeyAsync(value);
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

    partial void OnSelectedModelChanged(AiModelInfo? value)
    {
        if (value is not null)
            ModelName = value.ModelId;
    }

    [RelayCommand]
    private async Task LoadModelsAsync()
    {
        var provider = SelectedProviderOption?.Value;
        if (provider is not (AiProvider.Gemini or AiProvider.OpenRouter))
        {
            ModelCatalogStatus =
                "Select Gemini or OpenRouter to load its model list.";
            StatusMessage = ModelCatalogStatus;
            return;
        }

        if (provider == AiProvider.Gemini &&
            string.IsNullOrWhiteSpace(ApiKey))
        {
            ModelCatalogStatus = "Please enter your Gemini API key first.";
            StatusMessage = ModelCatalogStatus;
            return;
        }

        try
        {
            IsLoadingModels = true;
            ModelCatalogStatus = $"Loading available {provider} models...";
            StatusMessage = ModelCatalogStatus;

            var models = provider == AiProvider.Gemini
                ? await _geminiCatalog.GetModelsAsync(ApiKey)
                : await _openRouterCatalog.GetModelsAsync();

            AvailableModels.Clear();
            foreach (var model in models)
                AvailableModels.Add(model);

            SelectedModel =
                AvailableModels.FirstOrDefault(model =>
                    model.ModelId.Equals(
                        ModelName,
                        StringComparison.OrdinalIgnoreCase))
                ?? AvailableModels.FirstOrDefault();

            ModelCatalogStatus = models.Count > 0
                ? $"Successfully loaded {models.Count} {provider} models."
                : $"No compatible {provider} models were found.";
            StatusMessage = ModelCatalogStatus;
        }
        catch (Exception ex)
        {
            ModelCatalogStatus =
                $"Unable to load {provider} models: {ex.Message}";
            StatusMessage = ModelCatalogStatus;
            AppendLog(ModelCatalogStatus);
        }
        finally
        {
            IsLoadingModels = false;
        }
    }
}