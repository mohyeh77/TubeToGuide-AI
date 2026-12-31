// نعمل قالب للاعدادات علشان نقدر نسستم الدنيا فيها
using System.Text.Json;
using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services;

public sealed class SettingsService
{
    private readonly string _settingsPath;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,

        PropertyNameCaseInsensitive = true
    };

    public SettingsService()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData
            ),
            "YouTubeStudyGuide"
        );

        Directory.CreateDirectory(directory);

        _settingsPath = Path.Combine(
            directory,
            "settings.json"
        );
    }

    public async Task<AppSettings> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
            return AppSettings.CreateDefault();

        try
        {
            await using var stream = new FileStream(
                _settingsPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read
            );

            return await JsonSerializer.DeserializeAsync<AppSettings>(
                stream,
                _jsonOptions,
                cancellationToken
            ) ?? AppSettings.CreateDefault();
        }
        catch (JsonException)
        {
            return AppSettings.CreateDefault();
        }
    }

    public async Task SaveAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var temporaryPath =
            _settingsPath + "." +
            Guid.NewGuid().ToString("N") +
            ".tmp";

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    settings,
                    _jsonOptions,
                    cancellationToken
                );

                await stream.FlushAsync(
                    cancellationToken
                );
            }

            cancellationToken.ThrowIfCancellationRequested();

            File.Move(
                temporaryPath,
                _settingsPath,
                overwrite: true
            );
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}