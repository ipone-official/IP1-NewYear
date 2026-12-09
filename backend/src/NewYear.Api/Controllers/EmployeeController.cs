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

    /// <summary>นำเข้ารายชื่อจากไฟล์ของ HR (เพิ่มคนใหม่ / อัปเดตคนเดิม) ตรวจทุกแถวก่อน ผิดแถวเดียวไม่บันทึกเลย</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("import")]
    public async Task<IActionResult> Import(List<EmployeeImportRow> body, CancellationToken ct)
    {
        var r = await service.ImportAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(r, $"เพิ่มใหม่ {r.Inserted:N0} คน อัปเดต {r.Updated:N0} คน"));
    }

    /// <summary>กำหนดฝั่งหลายคนพร้อมกัน site = FAC/HQ/NONE</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPut("sites")]
    public async Task<IActionResult> SaveSites(List<EmpSiteSave> body, CancellationToken ct)
    {
        var r = await service.EmpSiteSaveAsync(body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(r, $"บันทึกแล้ว {r.Affected} คน"));
    }

    /// <summary>ไฟล์ Excel สำหรับ HR: รายชื่อปัจจุบัน + คอลัมน์ให้กรอก (เลขบัตรว่างไว้เสมอ เพราะไม่ได้เก็บเลขเต็ม)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("template")]
    public async Task<IActionResult> Template(CancellationToken ct)
    {
        var emps = (await service.ListAsync(new EmployeeQuery(null, null, null, null, null, null, 1, 5000), ct)).Items;
        return File(ExcelReports.EmployeeTemplate(emps), ExcelReports.ContentType, $"employees-{DateTime.Now:yyyyMMdd}.xlsx");
    }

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
        var channel = Channels.Norm(body.Channel);
        if (string.IsNullOrWhiteSpace(body.EmpCode)) return await StartMail(new MailBatchStart(body.Site ?? "", channel), ct);
        if (channel == Channels.Sms)
        {
            var (phone, segments, credit) = await links.SendSmsAsync(body.EmpCode, config["Sms:Message"], config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), ct);
            var left = credit is null ? "" : $" (เครดิตคงเหลือ {credit:N0})";
            return Ok(ApiResponse.Ok(new { phone, segments, credit }, $"ส่ง SMS ไปที่ {phone} แล้ว{left}"));
        }
        var (sent, failed, noEmail) = await links.SendAsync("", body.EmpCode, config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), ct);
        if (noEmail > 0) throw new AppException("พนักงานคนนี้ไม่มีอีเมลในระบบ");
        return Ok(ApiResponse.Ok(new { sent, failed, noEmail }, $"ส่งแล้ว {sent} คน"));
    }

    private int PerMinute => config.GetValue("Graph:PerMinute", MailQueueService.PerMinuteDefault);
    private int Rate(string channel) => channel == Channels.Sms ? config.GetValue("Sms:PerMinute", MailQueueService.SmsPerMinuteDefault) : PerMinute;

    /// <summary>ตัวอย่างข้อความ SMS ของพนักงาน (ไม่ส่งจริง) พร้อมจำนวนเครดิตต่อคน</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("~/api/sms/preview")]
    public IActionResult SmsPreview([FromServices] ISmsSender sms)
    {
        var text = SmsText.Build(config["Sms:Message"], "ชื่อ นามสกุล", links.BuildShortLink("000000", config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60)));
        return Ok(ApiResponse.Ok(new { text, length = text.Length, segments = SmsText.Segments(text), configured = sms.IsConfigured }));
    }

    /// <summary>เริ่มส่งลิงก์ทั้งฝั่ง: เข้าคิว แล้วงานเบื้องหลังทยอยส่งตามโควตา</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("~/api/mail-batches")]
    public async Task<IActionResult> StartMail([FromBody] MailBatchStart body, CancellationToken ct)
    {
        var channel = Channels.Norm(body.Channel);
        var b = await mailQueue.StartAsync(body.Site, channel, User.UserName(), Rate(channel), ct);
        var msg = b.Total == 0 ? "ไม่มีใครต้องส่ง" : $"เข้าคิวแล้ว {b.Total:N0} คน";
        return Ok(ApiResponse.Ok(b, msg));
    }

    /// <summary>ความคืบหน้ารอบส่งล่าสุดของฝั่ง</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpGet("~/api/mail-batches/latest")]
    public async Task<IActionResult> LatestMail([FromQuery] string site, [FromQuery] string? channel, CancellationToken ct)
    {
        var c = Channels.Norm(channel);
        return Ok(ApiResponse.Ok(await mailQueue.GetAsync(null, site, c, Rate(c), ct)));
    }

    /// <summary>action = retry (ส่งซ้ำคนที่ล้มเหลว) / cancel (หยุดส่งที่เหลือ)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("~/api/mail-batches/{batchId:int}/{op:regex(^(retry|cancel)$)}")]
    public async Task<IActionResult> ActMail(int batchId, string op, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await mailQueue.ActAsync(batchId, op.ToUpperInvariant(), User.UserName(), Rate, ct)));
}

public sealed record SendLinksRequest(string? Site, string? EmpCode, string? Channel = null);
public sealed record MailBatchStart(string Site, string? Channel = null);
