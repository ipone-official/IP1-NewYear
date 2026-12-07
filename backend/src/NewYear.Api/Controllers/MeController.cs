using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Checkin;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize(Policy = Policies.Employee)]
public sealed class MeController(MeService me, CheckinService checkin) : ControllerBase
{
    /// <summary>ข้อมูลของฉัน: QR ประจำตัว, งานที่ไป, สถานะเช็คอิน, ประวัติรางวัล</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await me.GetAsync(User.ToCurrentUser(), ct)));

    /// <summary>เช็คอินเองจาก QR บนจอหน้างาน</summary>
    [HttpPost("checkin")]
    public async Task<IActionResult> SelfCheckin(SelfRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await checkin.SelfAsync(body, User.ToCurrentUser(), ct)));
}
