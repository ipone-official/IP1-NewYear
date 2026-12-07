using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Checkin;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Event;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public sealed class EventController(EventService service, DrawService draws, CheckinService checkin, IConfiguration config) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(ApiResponse.Ok(await service.ListAsync(ct)));

    [HttpGet("{eventId:int}")]
    public async Task<IActionResult> Get(int eventId, CancellationToken ct) => Ok(ApiResponse.Ok(await service.GetAsync(eventId, ct)));

    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(EventSave body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.CreateAsync(body, User.UserName(), ct), "บันทึกสำเร็จ"));

    [Authorize(Policy = Policies.Admin)]
    [HttpPut("{eventId:int}")]
    public async Task<IActionResult> Update(int eventId, EventSave body, CancellationToken ct)
    {
        await service.UpdateAsync(eventId, body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(eventId, "บันทึกสำเร็จ"));
    }

    /// <summary>ยอดคนเข้างาน + แยกแผนก + คนล่าสุด (dashboard / จอใหญ่)</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{eventId:int}/dashboard")]
    public async Task<IActionResult> Dashboard(int eventId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.DashboardAsync(eventId, ct)));

    /// <summary>ประกาศผลรางวัล (จับฉลาก + รางวัลใหญ่) ทุกคนดูได้</summary>
    [HttpGet("{eventId:int}/winners")]
    public async Task<IActionResult> Winners(int eventId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await draws.ListAsync(new DrawQuery(eventId, null, null, "ACTIVE", null, ExcludeGift: true, PageSize: 2000), ct)));

    /// <summary>QR เช็คอินบนจอหน้างาน (เปลี่ยนทุก ~30 วินาที)</summary>
    [Authorize(Policy = Policies.Staff)]
    [HttpGet("{eventId:int}/qr")]
    public IActionResult RotatingQr(int eventId) =>
        Ok(ApiResponse.Ok(checkin.RotatingQr(eventId, PublicUrl())));

    private string PublicUrl()
    {
        // ใช้ที่อยู่เว็บที่จอเปิดอยู่จริง (Referer) ไม่งั้นใช้ค่า App:PublicUrl
        var configured = config["App:PublicUrl"]!;
        if (config.GetValue("App:UseFixedPublicUrl", false)) return configured;
        // เปลี่ยนแค่โดเมน (เช่นเปิดจอด้วย IP) ส่วนโฟลเดอร์หน้าเว็บใช้ตาม App:PublicUrl เช่น /Web-HappyNewYear
        var path = new Uri(configured).AbsolutePath.TrimEnd('/');
        return Uri.TryCreate(Request.Headers.Referer.ToString(), UriKind.Absolute, out var r)
            ? r.GetLeftPart(UriPartial.Authority) + path
            : configured;
    }
}
