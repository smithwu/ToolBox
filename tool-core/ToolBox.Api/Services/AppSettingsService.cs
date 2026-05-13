using Microsoft.EntityFrameworkCore;
using ToolBox.Api.Data;
using ToolBox.Api.Data.Entities;

namespace ToolBox.Api.Services;

public sealed class AppSettingsService : IAppSettingsService
{
    public const string LoginPasswordKey = "LoginPassword";

    private readonly AppDbContext _dbContext;

    public AppSettingsService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string?> GetValueAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _dbContext.AppSettings
            .Where(x => x.Key == key)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SetValueAsync(string key, string value, string description, CancellationToken cancellationToken = default)
    {
        var setting = await _dbContext.AppSettings.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);

        if (setting is null)
        {
            setting = new AppSettingEntity
            {
                Key = key,
                Value = value,
                Description = description,
                UpdatedAt = DateTime.Now
            };

            _dbContext.AppSettings.Add(setting);
        }
        else
        {
            setting.Value = value;
            setting.Description = description;
            setting.UpdatedAt = DateTime.Now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Dictionary<string, string>> GetPublicSettingsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.AppSettings
            .Where(x => x.Key != LoginPasswordKey)
            .ToDictionaryAsync(x => x.Key, x => x.Value, cancellationToken);
    }
}
