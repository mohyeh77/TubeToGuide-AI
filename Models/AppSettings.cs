namespace YouTubeStudyGuide.Models;

public sealed class AppSettings
{
    public AiProvider SelectedProvider { get; set; } =
        AiProvider.Gemini;

    public string GeminiModel { get; set; } =
        "gemini-2.5-flash";

    public string OpenRouterModel { get; set; } =
        "google/gemini-2.5-flash";

    public string OpenAiModel { get; set; } =
        "gpt-4o";

    public string CustomModel { get; set; } =
        "llama3";

    public string CustomBaseUrl { get; set; } =
        "http://localhost:11434/v1";

    public bool SaveKeysLocally { get; set; } = false;

    public bool PreferManualCaptions { get; set; } = true;

    public WorkflowOptions Workflow { get; set; } = new();

    public string LastOutputDirectory { get; set; } =
        string.Empty;

    public static AppSettings CreateDefault()
    {
        return new AppSettings();
    }
}