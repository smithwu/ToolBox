namespace ToolBox.Api.Services;

public interface IAppSettingsService
{
    Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default);

    Task SetValueAsync(string key, string value, string description, CancellationToken cancellationToken = default);

    Task<Dictionary<string, string>> GetPublicSettingsAsync(CancellationToken cancellationToken = default);
}
