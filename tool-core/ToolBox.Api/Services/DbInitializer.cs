using Microsoft.EntityFrameworkCore;
using ToolBox.Api.Data;
using ToolBox.Api.Data.Entities;

namespace ToolBox.Api.Services;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, string fallbackPassword, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        var loginPasswordExists = await dbContext.AppSettings
            .AnyAsync(x => x.Key == AppSettingsService.LoginPasswordKey, cancellationToken);

        if (!loginPasswordExists)
        {
            dbContext.AppSettings.Add(new AppSettingEntity
            {
                Key = AppSettingsService.LoginPasswordKey,
                Value = fallbackPassword,
                Description = "系统登录密码",
                UpdatedAt = DateTime.Now
            });
        }

        var today = DateTime.Now.Date;
        var expiredTasks = await dbContext.TaskRecords
            .Where(x => x.CreatedAt < today)
            .ToListAsync(cancellationToken);

        if (expiredTasks.Count > 0)
        {
            dbContext.TaskRecords.RemoveRange(expiredTasks);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
