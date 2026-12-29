using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using YouTubeStudyGuide.Services;
using YouTubeStudyGuide.Services.AI;
using YouTubeStudyGuide.ViewModels;
using YouTubeStudyGuide.Views;

namespace YouTubeStudyGuide;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();

        ConfigureServices(services);

        _serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is
            IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow =
                _serviceProvider.GetRequiredService<MainWindow>();

            desktop.MainWindow = mainWindow;

            desktop.Exit += (_, _) =>
            {
                _serviceProvider.Dispose();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(
        IServiceCollection services)
    {
        // -----------------------------------------------------
        // HTTP CLIENT
        // -----------------------------------------------------

        services.AddSingleton(_ =>
            new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            }
        );

        // -----------------------------------------------------
        // CORE SERVICES
        // -----------------------------------------------------

        services.AddSingleton<TranscriptService>();

        services.AddSingleton<MediaProcessorService>();

        services.AddSingleton<ExportService>();

        services.AddSingleton<SettingsService>();

        services.AddSingleton<ISecretStore, PlatformSecretStore>();

        // -----------------------------------------------------
        // AI PROVIDERS
        // -----------------------------------------------------

        services.AddSingleton<GeminiStudyGuideService>();

        services.AddSingleton<OpenAiStudyGuideService>();

        services.AddSingleton<GeminiModelCatalogService>();

        services.AddSingleton<OpenRouterModelCatalogService>();

        services.AddSingleton<AiStudyGuideGeneratorFactory>();

        // -----------------------------------------------------
        // VIEWMODELS
        // -----------------------------------------------------

        services.AddTransient<MainWindowViewModel>();

        // -----------------------------------------------------
        // VIEWS
        // -----------------------------------------------------

        services.AddTransient<MainWindow>();
    }
}