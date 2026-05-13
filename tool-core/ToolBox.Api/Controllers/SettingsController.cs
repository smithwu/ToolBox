using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToolBox.Api.Models;
using ToolBox.Api.Services;

namespace ToolBox.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private readonly IAppSettingsService _appSettingsService;
    private readonly IFileSystemBrowserService _fileSystemBrowserService;

    public SettingsController(IAppSettingsService appSettingsService, IFileSystemBrowserService fileSystemBrowserService)
    {
        _appSettingsService = appSettingsService;
        _fileSystemBrowserService = fileSystemBrowserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<object>>> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await _appSettingsService.GetPublicSettingsAsync(cancellationToken);
        var accessScope = _fileSystemBrowserService.GetAccessScope();

        return Ok(ApiResponse<object>.Ok(new
        {
            appSettings = settings,
            fileSystemAccess = accessScope
        }));
    }

    [HttpPut("password")]
    public async Task<ActionResult<ApiResponse<object>>> UpdatePassword([FromBody] UpdatePasswordRequest request, CancellationToken cancellationToken)
    {
        var currentPassword = await _appSettingsService.GetValueAsync(AppSettingsService.LoginPasswordKey, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(ApiResponse<object>.Fail("新密码不能为空"));
        }

        if (currentPassword != request.OldPassword)
        {
            return BadRequest(ApiResponse<object>.Fail("原密码错误"));
        }

        await _appSettingsService.SetValueAsync(
            AppSettingsService.LoginPasswordKey,
            request.NewPassword,
            "系统登录密码",
            cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { updated = true }, "密码更新成功"));
    }
}
