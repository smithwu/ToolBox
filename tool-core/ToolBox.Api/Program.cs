using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using ToolBox.Api.Data;
using ToolBox.Api.Hubs;
using ToolBox.Api.Infrastructure;
using ToolBox.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 配置 Serilog - 使用 AppDomain.BaseDirectory 作为日志根目录
var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "toolbox-.log");
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.File(
        logPath,
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
    )
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default"))
);

var jwtOptions =
    builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey));

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (
                    !string.IsNullOrWhiteSpace(accessToken)
                    && path.StartsWithSegments("/hubs/tasks")
                )
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddSignalR().AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddOpenApi();

builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<IAppSettingsService, AppSettingsService>();
builder.Services.AddSingleton<IFileSystemBrowserService, FileSystemBrowserService>();
builder.Services.AddSingleton<ITaskManager, DbTaskManager>();

var app = builder.Build();

var authOptions = app
    .Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthOptions>>()
    .Value;
await DbInitializer.InitializeAsync(app.Services, authOptions.Password);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var webRootPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot");

if (Directory.Exists(webRootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles(
        new StaticFileOptions { FileProvider = new PhysicalFileProvider(webRootPath) }
    );
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TaskHub>("/hubs/tasks");

if (Directory.Exists(webRootPath))
{
    app.MapFallbackToFile("index.html");
}

app.Run();
