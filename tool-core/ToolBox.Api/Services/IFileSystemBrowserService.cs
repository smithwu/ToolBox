using ToolBox.Api.Models;

namespace ToolBox.Api.Services;

public interface IFileSystemBrowserService
{
    Task<IReadOnlyCollection<FileSystemDriveDto>> GetDrivesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<FileSystemShortcutDto>> GetShortcutsAsync(CancellationToken cancellationToken = default);

    Task<FileSystemListResultDto> ListDirectoryAsync(string path, CancellationToken cancellationToken = default);

    Task<FileSystemValidationResultDto> ValidatePathAsync(FileSystemValidationRequest request, CancellationToken cancellationToken = default);

    FileSystemAccessScopeDto GetAccessScope();

    string NormalizeAndEnsureAllowedPath(string path);
}
