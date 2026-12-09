using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Checkin;
using NewYear.Core.Features.Draw;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize(Policy = Policies.Employee)]
public sealed class MeController(MeService me, CheckinService checkin, DrawService draws) : ControllerBase
{
    /// <summary>ข้อมูลของฉัน: QR ประจำตัว, งานที่ไป, สถานะเช็คอิน, ประวัติรางวัล</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await me.GetAsync(User.ToCurrentUser(), ct)));

    /// <summary>เช็คอินเองจาก QR บนจอหน้างาน</summary>
    [HttpPost("checkin")]
    public async Task<IActionResult> SelfCheckin(SelfRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await checkin.SelfAsync(body, User.ToCurrentUser(), ct)));

    /// <summary>กดสุ่มของขวัญชุด A/B (ต้องเช็คอินงานนี้แล้ว สุ่มได้ครั้งเดียว)</summary>
    [HttpPost("gift-spin")]
    public async Task<IActionResult> GiftSpin(GiftSpinRequest body, CancellationToken ct)
    {
        var u = User.ToCurrentUser();
        if (u.EmpCode is null) throw new AppException("บัญชีนี้ไม่ใช่พนักงาน", 403);
        return Ok(ApiResponse.Ok(await draws.GiftSpinAsync(body.EventId, u.EmpCode, u.UserName, ct)));
    }
}
