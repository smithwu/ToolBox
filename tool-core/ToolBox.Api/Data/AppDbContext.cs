using Microsoft.EntityFrameworkCore;
using ToolBox.Api.Data.Entities;

namespace ToolBox.Api.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<AppSettingEntity> AppSettings => Set<AppSettingEntity>();

    public DbSet<TaskRecordEntity> TaskRecords => Set<TaskRecordEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppSettingEntity>(entity =>
        {
            entity.ToTable("AppSettings");
            entity.HasKey(x => x.Key);
            entity.Property(x => x.Key).HasMaxLength(100);
            entity.Property(x => x.Value).HasMaxLength(2000);
            entity.Property(x => x.Description).HasMaxLength(200);
        });

        modelBuilder.Entity<TaskRecordEntity>(entity =>
        {
            entity.ToTable("TaskRecords");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(200);
            entity.Property(x => x.Type).HasMaxLength(100);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.CurrentStep).HasMaxLength(500);
            entity.Property(x => x.Result).HasMaxLength(2000);
            entity.Property(x => x.ErrorMessage).HasMaxLength(2000);
            entity.HasIndex(x => x.CreatedAt);
            entity.HasIndex(x => x.Status);
        });
    }
}
