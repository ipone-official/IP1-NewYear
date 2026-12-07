using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Draw;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/events/{eventId:int}/prizes")]
[Authorize(Policy = Policies.Staff)]
public sealed class PrizeController(DrawService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int eventId, [FromQuery] string? prizeType, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.PrizeListAsync(eventId, prizeType, ct)));

    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(int eventId, PrizeCreate body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.PrizeCreateAsync(body with { EventId = eventId }, User.UserName(), ct), "บันทึกสำเร็จ"));

    [Authorize(Policy = Policies.Admin)]
    [HttpPut("{prizeId:int}")]
    public async Task<IActionResult> Update(int eventId, int prizeId, PrizeUpdate body, CancellationToken ct)
    {
        await service.PrizeUpdateAsync(eventId, prizeId, body, User.UserName(), ct);
        return Ok(ApiResponse.Ok(prizeId, "บันทึกสำเร็จ"));
    }

    [Authorize(Policy = Policies.Admin)]
    [HttpDelete("{prizeId:int}")]
    public async Task<IActionResult> Delete(int eventId, int prizeId, CancellationToken ct)
    {
        await service.PrizeDeleteAsync(eventId, prizeId, User.UserName(), ct);
        return Ok(ApiResponse.Ok(prizeId, "ลบแล้ว"));
    }
}

[ApiController]
[Route("api/events/{eventId:int}/draws")]
[Authorize(Policy = Policies.Staff)]
public sealed class DrawController(DrawService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int eventId, [FromQuery] string? prizeType, [FromQuery] int? prizeId, [FromQuery] string? status,
        [FromQuery] string? keyword, [FromQuery] bool excludeGift = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default) =>
        Ok(ApiResponse.Ok(await service.ListAsync(new DrawQuery(eventId, prizeType, prizeId, status, keyword, excludeGift, page, pageSize), ct)));

    /// <summary>กดสุ่มรางวัล (จับฉลาก/รางวัลใหญ่)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost]
    public async Task<IActionResult> Draw(int eventId, DrawRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.DrawAsync(body with { EventId = eventId }, User.UserName(), ct)));

    /// <summary>ตรวจรายชื่อผู้ได้รางวัลจากการจับฉลากนอกระบบ (ยังไม่บันทึก)</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("manual/check")]
    public async Task<IActionResult> ManualCheck(int eventId, DrawManualRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ManualCheckAsync(eventId, body, ct)));

    /// <summary>บันทึกผู้ได้รางวัลจากการจับฉลากนอกระบบ</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("manual")]
    public async Task<IActionResult> ManualSave(int eventId, DrawManualRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ManualSaveAsync(eventId, body, User.UserName(), ct), "บันทึกผู้ได้รางวัลแล้ว"));

    /// <summary>รายชื่อสำหรับแอนิเมชันหมุนบนจอ</summary>
    [HttpGet("pool")]
    public async Task<IActionResult> Pool(int eventId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.PoolAsync(eventId, ct)));

    /// <summary>ยกเลิกผล (คนถูกไม่อยู่) แล้วสุ่มใหม่ได้</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("{drawId:int}/void")]
    public async Task<IActionResult> Void(int eventId, int drawId, VoidRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.VoidAsync(drawId, body.Reason, User.UserName(), ct), "ยกเลิกผลแล้ว"));

    /// <summary>กดรับรางวัลจากรายการ</summary>
    [HttpPost("{drawId:int}/claim")]
    public async Task<IActionResult> Claim(int eventId, int drawId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ClaimAsync(drawId, User.UserName(), ct), "บันทึกรับรางวัลแล้ว"));

    /// <summary>สแกนที่จุดแจกของ (QR รับรางวัล หรือ QR ประจำตัว)</summary>
    [HttpPost("claim-scan")]
    public async Task<IActionResult> ClaimScan(int eventId, CodeRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ClaimScanAsync(eventId, body.Code, User.UserName(), ct)));

    /// <summary>แจกชุดของขวัญให้คนที่เช็คอินแล้วแต่ยังไม่ได้</summary>
    [Authorize(Policy = Policies.Admin)]
    [HttpPost("gift-backfill")]
    public async Task<IActionResult> GiftBackfill(int eventId, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.GiftBackfillAsync(eventId, User.UserName(), ct)));
}
