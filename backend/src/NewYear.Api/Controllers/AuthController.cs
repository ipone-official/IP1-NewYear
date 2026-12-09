using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService service, IConfiguration config, IWebHostEnvironment env) : ControllerBase
{
    /// <summary>Login ด้วยรหัสพนักงาน + เลขบัตรประชาชนหรือเบอร์โทร</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.LoginAsync(body, ct)));

    /// <summary>เข้าด้วยลิงก์ส่วนตัวจากอีเมล</summary>
    [HttpPost("link")]
    public async Task<IActionResult> Link(LinkRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.LoginLinkAsync(body, ct)));

    /// <summary>ใช้ตอนพัฒนาเท่านั้น (Development + App:DevLogin = true)</summary>
    [HttpPost("dev")]
    public async Task<IActionResult> Dev(DevLoginRequest body, CancellationToken ct)
    {
        if (!env.IsDevelopment() || !config.GetValue("App:DevLogin", false)) return NotFound();
        return Ok(ApiResponse.Ok(await service.LoginDevAsync(body, ct)));
    }

    [HttpGet("config")]
    public IActionResult Config() =>
        Ok(ApiResponse.Ok(new { devLogin = env.IsDevelopment() && config.GetValue("App:DevLogin", false) }));

    [Authorize]
    [HttpGet("whoami")]
    public IActionResult WhoAmI() => Ok(ApiResponse.Ok(User.ToCurrentUser()));
}
