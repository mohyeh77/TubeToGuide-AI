namespace YouTubeStudyGuide.Services;

public interface ISecretStore
{
    Task SaveAsync(
        string name,
        string secret,
        CancellationToken cancellationToken = default);

    Task<string?> GetAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string name,
        CancellationToken cancellationToken = default);
}