using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ToolBox.Api.Infrastructure;
using ToolBox.Api.Models;
using ToolBox.Api.Services;

namespace ToolBox.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly JwtOptions _jwtOptions;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IAppSettingsService _appSettingsService;

    public AuthController(
        IOptions<JwtOptions> jwtOptions,
        JwtTokenService jwtTokenService,
        IAppSettingsService appSettingsService)
    {
        _jwtOptions = jwtOptions.Value;
        _jwtTokenService = jwtTokenService;
        _appSettingsService = appSettingsService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var password = await _appSettingsService.GetValueAsync(AppSettingsService.LoginPasswordKey, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password != password)
        {
            return Unauthorized(ApiResponse<LoginResponse>.Fail("密码错误"));
        }

        var token = _jwtTokenService.CreateToken();

        return Ok(ApiResponse<LoginResponse>.Ok(new LoginResponse
        {
            Token = token,
            ExpiresIn = _jwtOptions.ExpiresInHours * 3600
        }, "登录成功"));
    }

    [HttpGet("verify")]
    [Authorize]
    public ActionResult<ApiResponse<object>> Verify()
    {
        return Ok(ApiResponse<object>.Ok(new { valid = true }, "Token 有效"));
    }
}
