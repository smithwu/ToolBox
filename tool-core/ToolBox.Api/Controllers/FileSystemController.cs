using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolBox.Api.Models;
using ToolBox.Api.Services;

namespace ToolBox.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/fs")]
public sealed class FileSystemController : ControllerBase
{
    private readonly IFileSystemBrowserService _fileSystemBrowserService;

    public FileSystemController(IFileSystemBrowserService fileSystemBrowserService)
    {
        _fileSystemBrowserService = fileSystemBrowserService;
    }

    [HttpGet("drives")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<FileSystemDriveDto>>>> GetDrives(CancellationToken cancellationToken)
    {
        var drives = await _fileSystemBrowserService.GetDrivesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<FileSystemDriveDto>>.Ok(drives));
    }

    [HttpGet("shortcuts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<FileSystemShortcutDto>>>> GetShortcuts(CancellationToken cancellationToken)
    {
        var shortcuts = await _fileSystemBrowserService.GetShortcutsAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<FileSystemShortcutDto>>.Ok(shortcuts));
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<FileSystemListResultDto>>> ListDirectory([FromQuery] string path, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _fileSystemBrowserService.ListDirectoryAsync(path, cancellationToken);
            return Ok(ApiResponse<FileSystemListResultDto>.Ok(result));
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or DirectoryNotFoundException or InvalidOperationException or IOException)
        {
            return BadRequest(ApiResponse<FileSystemListResultDto>.Fail(ex.Message));
        }
    }

    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<FileSystemValidationResultDto>>> Validate([FromBody] FileSystemValidationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _fileSystemBrowserService.ValidatePathAsync(request, cancellationToken);
            return Ok(ApiResponse<FileSystemValidationResultDto>.Ok(result));
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or IOException)
        {
            return BadRequest(ApiResponse<FileSystemValidationResultDto>.Fail(ex.Message));
        }
    }
}
