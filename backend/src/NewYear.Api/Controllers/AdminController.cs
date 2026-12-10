using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Excel;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.AppUser;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Policy = Policies.Admin)]
public sealed class AdminController(AppUserService users, EmployeeService employees, DrawService draws, EventService events) : ControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken ct) => Ok(ApiResponse.Ok(await users.ListAsync(ct)));

    [HttpPut("users")]
    public async Task<IActionResult> SaveUser(AppUserSave body, CancellationToken ct)
    {
        await users.SaveAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(body.UserName, "บันทึกสำเร็จ"));
    }

    /// <summary>สร้างบัญชีเจ้าหน้าที่ (ไม่ใช่พนักงาน) เข้าระบบด้วยชื่อผู้ใช้ + รหัสผ่าน</summary>
    [HttpPost("accounts")]
    public async Task<IActionResult> CreateAccount(AppAccountCreate body, CancellationToken ct)
    {
        await users.CreateAccountAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(body.UserName.Trim().ToLowerInvariant(), "สร้างบัญชีแล้ว"));
    }

    [HttpPut("accounts/{userName}/password")]
    public async Task<IActionResult> SetPassword(string userName, AppAccountPassword body, CancellationToken ct)
    {
        await users.SetPasswordAsync(userName, body.Password, User.UserName(), ct);
        return Ok(ApiResponse.Ok(userName, "เปลี่ยนรหัสผ่านแล้ว"));
    }

    [HttpDelete("users/{userName}")]
    public async Task<IActionResult> DeleteUser(string userName, CancellationToken ct)
    {
        await users.DeleteAsync(userName, User.UserName(), ct);
        return Ok(ApiResponse.Ok(userName, "ลบสิทธิ์แล้ว"));
    }

    [HttpGet("audit")]
    public async Task<IActionResult> Audit([FromQuery] AuditQuery q, CancellationToken ct) => Ok(ApiResponse.Ok(await users.AuditAsync(q, ct)));

    /// <summary>Export รายชื่อ + สถานะเช็คอิน (.xlsx มีตัวกรอง + ชีตสรุป)</summary>
    [HttpGet("events/{eventId:int}/export/checkin")]
    public async Task<IActionResult> ExportCheckin(int eventId, CancellationToken ct)
    {
        var ev = await events.GetAsync(eventId, ct);
        var rows = (await employees.ListAsync(new EmployeeQuery(null, ev.Site, null, eventId, null, true, 1, 5000), ct)).Items;
        return File(ExcelReports.Checkin(ev.EventName, rows), ExcelReports.ContentType, $"checkin-{ev.EventCode}.xlsx");
    }

    /// <summary>Export ผู้ได้รับรางวัล + สถานะรับของ (.xlsx)</summary>
    [HttpGet("events/{eventId:int}/export/draws")]
    public async Task<IActionResult> ExportDraws(int eventId, CancellationToken ct)
    {
        var ev = await events.GetAsync(eventId, ct);
        var page = await draws.ListAsync(new DrawQuery(eventId, null, null, null, null, PageSize: 5000), ct);
        var rows = page.Items.OrderBy(d => d.PrizeType).ThenBy(d => d.PrizeName);
        return File(ExcelReports.Draws(rows), ExcelReports.ContentType, $"prizes-{ev.EventCode}.xlsx");
    }
}
