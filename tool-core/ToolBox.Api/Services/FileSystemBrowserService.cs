using System.Runtime.InteropServices;
using ToolBox.Api.Models;

namespace ToolBox.Api.Services;

public sealed class FileSystemBrowserService : IFileSystemBrowserService
{
    private static readonly string[] WindowsBlockedRoots = [@"C:\"];

    private static readonly string[] LinuxBlockedPrefixes =
    [
        "/bin",
        "/boot",
        "/dev",
        "/etc",
        "/lib",
        "/lib64",
        "/proc",
        "/root",
        "/run",
        "/sbin",
        "/snap",
        "/srv",
        "/sys",
        "/usr",
        "/var"
    ];

    public Task<IReadOnlyCollection<FileSystemDriveDto>> GetDrivesAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        var drives = DriveInfo.GetDrives()
            .Where(drive => drive.IsReady)
            .Where(drive => IsAllowedRoot(drive.RootDirectory.FullName))
            .Select(drive => new FileSystemDriveDto
            {
                Name = drive.Name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path = ToPublicPath(drive.RootDirectory.FullName),
                Type = drive.DriveType.ToString(),
                Label = SafeGetVolumeLabel(drive)
            })
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<FileSystemDriveDto>>(drives);
    }

    public Task<IReadOnlyCollection<FileSystemShortcutDto>> GetShortcutsAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        var candidates = new List<(string Label, string? Path)>
        {
            ("项目目录", Environment.CurrentDirectory),
            ("用户目录", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            ("桌面", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)),
            ("文档", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)),
            ("下载", GetDownloadsPath())
        };

        var shortcuts = candidates
            .Where(item => !string.IsNullOrWhiteSpace(item.Path))
            .Select(item => new { item.Label, Path = item.Path! })
            .Where(item => Directory.Exists(item.Path))
            .Select(item => new
            {
                item.Label,
                NormalizedPath = NormalizeIfAllowed(item.Path)
            })
            .Where(item => item.NormalizedPath is not null)
            .DistinctBy(item => item.NormalizedPath)
            .Select(item => new FileSystemShortcutDto
            {
                Label = item.Label,
                Path = item.NormalizedPath!,
                Type = "directory"
            })
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<FileSystemShortcutDto>>(shortcuts);
    }

    public Task<FileSystemListResultDto> ListDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        var normalizedPath = NormalizeAndEnsureAllowedPath(path);

        if (!Directory.Exists(normalizedPath))
        {
            throw new DirectoryNotFoundException("目录不存在");
        }

        var directoryInfo = new DirectoryInfo(normalizedPath);
        var parentPath = directoryInfo.Parent?.FullName;

        if (!string.IsNullOrWhiteSpace(parentPath) && !IsPathAllowed(parentPath))
        {
            parentPath = null;
        }

        var directories = directoryInfo.GetDirectories()
            .Where(directory => IsPathAllowed(directory.FullName))
            .OrderBy(directory => directory.Name, StringComparer.OrdinalIgnoreCase)
            .Select(directory => new FileSystemEntryDto
            {
                Name = directory.Name,
                Path = ToPublicPath(directory.FullName),
                Type = "directory",
                ModifiedAt = directory.LastWriteTime,
                HasChildren = HasChildren(directory)
            })
            .ToList();

        var files = directoryInfo.GetFiles()
            .OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .Select(file => new FileSystemEntryDto
            {
                Name = file.Name,
                Path = ToPublicPath(file.FullName),
                Type = "file",
                Size = file.Length,
                Extension = file.Extension,
                ModifiedAt = file.LastWriteTime
            })
            .ToList();

        return Task.FromResult(new FileSystemListResultDto
        {
            Path = ToPublicPath(directoryInfo.FullName),
            ParentPath = string.IsNullOrWhiteSpace(parentPath) ? null : ToPublicPath(parentPath),
            Directories = directories,
            Files = files
        });
    }

    public Task<FileSystemValidationResultDto> ValidatePathAsync(FileSystemValidationRequest request, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        var normalizedPath = NormalizeAndEnsureAllowedPath(request.Path);
        var directoryExists = Directory.Exists(normalizedPath);
        var fileExists = File.Exists(normalizedPath);
        var exists = directoryExists || fileExists;
        var type = directoryExists ? "directory" : fileExists ? "file" : "unknown";

        if (request.ExpectedType.Equals("directory", StringComparison.OrdinalIgnoreCase) && exists && !directoryExists)
        {
            throw new InvalidOperationException("该路径不是目录");
        }

        if (request.ExpectedType.Equals("file", StringComparison.OrdinalIgnoreCase) && exists && !fileExists)
        {
            throw new InvalidOperationException("该路径不是文件");
        }

        return Task.FromResult(new FileSystemValidationResultDto
        {
            Path = ToPublicPath(normalizedPath),
            Exists = exists,
            Type = type,
            Readable = exists,
            Writable = CanWrite(normalizedPath, directoryExists)
        });
    }

    public FileSystemAccessScopeDto GetAccessScope()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var allowedRoots = DriveInfo.GetDrives()
                .Where(drive => drive.IsReady)
                .Select(drive => drive.RootDirectory.FullName)
                .Where(root => IsAllowedRoot(root))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(root => root, StringComparer.OrdinalIgnoreCase)
                .Select(ToPublicPath)
                .ToList();

            return new FileSystemAccessScopeDto
            {
                OperatingSystem = "Windows",
                AllowedRoots = allowedRoots,
                BlockedRoots = WindowsBlockedRoots.Select(ToPublicPath).ToList(),
                PolicySummary = "Windows 下默认禁止访问 C 盘，允许访问其他已就绪盘符。"
            };
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return new FileSystemAccessScopeDto
            {
                OperatingSystem = "Linux",
                AllowedRoots = ["/home", "/mnt", "/media", "/opt"],
                BlockedRoots = LinuxBlockedPrefixes.ToList(),
                PolicySummary = "Linux 下默认禁止访问系统关键目录，仅建议访问用户目录和挂载目录。"
            };
        }

        return new FileSystemAccessScopeDto
        {
            OperatingSystem = RuntimeInformation.OSDescription,
            AllowedRoots = ["/"],
            BlockedRoots = [],
            PolicySummary = "当前系统未定义专门限制，按通用路径规则处理。"
        };
    }

    public string NormalizeAndEnsureAllowedPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("路径不能为空");
        }

        var normalizedPath = Path.GetFullPath(ToSystemPath(path.Trim()));

        if (!IsPathAllowed(normalizedPath))
        {
            throw new UnauthorizedAccessException("该路径不在允许访问的范围内");
        }

        return normalizedPath;
    }

    private static string ToPublicPath(string path)
    {
        var normalizedPath = Path.GetFullPath(path);
        var publicPath = normalizedPath.Replace('\\', '/');

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) &&
            publicPath.Length >= 2 &&
            publicPath[1] == ':' &&
            !publicPath.EndsWith('/'))
        {
            if (string.Equals(Path.GetPathRoot(normalizedPath), normalizedPath, StringComparison.OrdinalIgnoreCase))
            {
                publicPath += '/';
            }
        }

        return publicPath;
    }

    private static string ToSystemPath(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return path.Replace('/', '\\');
        }

        return path.Replace('\\', '/');
    }

    private static bool HasChildren(DirectoryInfo directory)
    {
        try
        {
            return directory.EnumerateFileSystemInfos().Any();
        }
        catch
        {
            return false;
        }
    }

    private string? NormalizeIfAllowed(string path)
    {
        try
        {
            return ToPublicPath(NormalizeAndEnsureAllowedPath(path));
        }
        catch
        {
            return null;
        }
    }

    private static string? GetDownloadsPath()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (string.IsNullOrWhiteSpace(userProfile))
        {
            return null;
        }

        return Path.Combine(userProfile, "Downloads");
    }

    private static string SafeGetVolumeLabel(DriveInfo drive)
    {
        try
        {
            return drive.VolumeLabel;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool CanWrite(string path, bool isDirectory)
    {
        try
        {
            if (!isDirectory)
            {
                using var stream = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
                return true;
            }

            var tempFile = Path.Combine(path, $".toolbox_write_test_{Guid.NewGuid():N}.tmp");
            using (File.Create(tempFile))
            {
            }

            File.Delete(tempFile);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsAllowedRoot(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return !string.Equals(Path.GetPathRoot(path), @"C:\", StringComparison.OrdinalIgnoreCase);
        }

        return IsPathAllowed(path);
    }

    private static bool IsPathAllowed(string path)
    {
        var normalized = Path.GetFullPath(path);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            var root = Path.GetPathRoot(normalized);
            return !string.Equals(root, @"C:\", StringComparison.OrdinalIgnoreCase);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return LinuxBlockedPrefixes.All(prefix =>
                !normalized.Equals(prefix, StringComparison.Ordinal) &&
                !normalized.StartsWith(prefix + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        }

        return true;
    }
}
