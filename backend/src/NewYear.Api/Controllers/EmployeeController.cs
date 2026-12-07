using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Excel;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Employee;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize(Policy = Policies.Staff)]
public sealed class EmployeeController(EmployeeService service, LinkService links, MailQueueService mailQueue, IConfiguration config) : ControllerBase
{
    /// <summary>ค้นหารายชื่อ (staff ใช้ค้นชื่อเพื่อเช็คอินให้)</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] EmployeeQuery q, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ListAsync(q, ct)));

    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(EmployeeCreate body, CancellationToken ct)
    {
        await service.CreateAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(body.EmpCode, "เพิ่มรายชื่อแล้ว"));
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpPut("{empCode}")]
    public async Task<IActionResult> Update(string empCode, EmployeeUpdate body, CancellationToken ct)
    {
        await service.UpdateAsync(empCode, body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(empCode, "บันทึกสำเร็จ"));
    }

    /// <summary>กำหนดฝั่งหลายคนพร้อมกัน (เลือกจากตาราง หรือ import ไฟล์) site = FAC/HQ/NONE/DEPT</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPut("sites")]
    public async Task<IActionResult> SaveSites(List<EmpSiteSave> body, CancellationToken ct)
    {
        var r = await service.EmpSiteSaveAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(r, $"บันทึกแล้ว {r.Affected} คน"));
    }

    /// <summary>ไฟล์ Excel สำหรับกำหนดฝั่ง: dropdown + ตัวกรอง + สูตรสรุป</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("site-template")]
    public async Task<IActionResult> SiteTemplate(CancellationToken ct)
    {
        var emps = (await service.ListAsync(new EmployeeQuery(null, null, null, null, null, true, 1, 5000), ct)).Items;
        var depts = await service.DeptListAsync(ct);
        return File(ExcelReports.SiteTemplate(emps, depts), ExcelReports.ContentType, $"employee-site-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    /// <summary>ดึงรายชื่อล่าสุดจาก IP1PORTAL.dbo.M_UserAd</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("sync")]
    public async Task<IActionResult> Sync(CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.SyncAsync(User.UserName(), ct), "ดึงรายชื่อแล้ว"));

    /// <summary>ลิงก์ส่วนตัวของพนักงาน (คัดลอกส่งเองทาง Line ได้)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("{empCode}/link")]
    public IActionResult Link(string empCode) =>
        Ok(ApiResponse.Ok(links.BuildLink(empCode, config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60))));

    /// <summary>ดูตัวอย่างอีเมลบัตรเข้างานของพนักงาน (ไม่ส่งจริง)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("{empCode}/link-mail")]
    public async Task<IActionResult> LinkMailPreview(string empCode, CancellationToken ct) =>
        Content(await links.PreviewAsync(empCode, config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), ct), "text/html; charset=utf-8");

    /// <summary>ส่งลิงก์ส่วนตัวทางอีเมล คนเดียว (ส่งทันที)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("send-links")]
    public async Task<IActionResult> SendLinks([FromBody] SendLinksRequest body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.EmpCode)) return await StartMail(new MailBatchStart(body.Site ?? ""), ct);
        var (sent, failed, noEmail) = await links.SendAsync("", body.EmpCode, config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), ct);
        if (noEmail > 0) throw new AppException("พนักงานคนนี้ไม่มีอีเมลในระบบ");
        return Ok(ApiResponse.Ok(new { sent, failed, noEmail }, $"ส่งแล้ว {sent} คน"));
    }

    private int PerMinute => config.GetValue("Graph:PerMinute", MailQueueService.PerMinuteDefault);

    /// <summary>เริ่มส่งลิงก์ทั้งฝั่ง: เข้าคิว แล้วงานเบื้องหลังทยอยส่งตามโควตา</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("~/api/mail-batches")]
    public async Task<IActionResult> StartMail([FromBody] MailBatchStart body, CancellationToken ct)
    {
        var b = await mailQueue.StartAsync(body.Site, User.UserName(), PerMinute, ct);
        var msg = b.Total == 0 ? "ไม่มีใครต้องส่ง" : $"เข้าคิวแล้ว {b.Total:N0} คน";
        return Ok(ApiResponse.Ok(b, msg));
    }

    /// <summary>ความคืบหน้ารอบส่งล่าสุดของฝั่ง</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("~/api/mail-batches/latest")]
    public async Task<IActionResult> LatestMail([FromQuery] string site, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await mailQueue.GetAsync(null, site, PerMinute, ct)));

    /// <summary>action = retry (ส่งซ้ำคนที่ล้มเหลว) / cancel (หยุดส่งที่เหลือ)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("~/api/mail-batches/{batchId:int}/{op:regex(^(retry|cancel)$)}")]
    public async Task<IActionResult> ActMail(int batchId, string op, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await mailQueue.ActAsync(batchId, op.ToUpperInvariant(), User.UserName(), PerMinute, ct)));

    [Authorize(Policy = Policies.Admin)]
    [HttpGet("~/api/departments")]
    public async Task<IActionResult> Departments(CancellationToken ct) => Ok(ApiResponse.Ok(await service.DeptListAsync(ct)));

    /// <summary>กำหนดฝั่งให้แผนก (หลายแผนกพร้อมกัน)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPut("~/api/departments")]
    public async Task<IActionResult> SaveDepartments(List<DeptSiteSave> body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.DeptSaveAsync(body, User.UserName(), ct), "บันทึกสำเร็จ"));
}

public sealed record SendLinksRequest(string? Site, string? EmpCode);
public sealed record MailBatchStart(string Site);
